using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Services;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly")]
[Route("api/admin/vendor-finance")]
public sealed class AdminVendorFinanceController(RoshanDbContext db, AccountingPostingService posting) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var credits = await db.VendorLedgerEntries.Where(x => x.Amount > 0).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var debits = await db.VendorLedgerEntries.Where(x => x.Amount < 0).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var pending = await db.VendorPayoutRequests.Where(x => x.Status == "Pending" || x.Status == "Approved").SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var paid = await db.VendorPayoutRequests.Where(x => x.Status == "Paid").SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        return Ok(new { totalCredits = credits, totalDebits = Math.Abs(debits), pendingPayouts = pending, manuallyMarkedPaid = paid,
            ledgerNet = credits + debits, currency = "TOMAN", note = "پرداخت‌های دستی فقط پس از ثبت مرجع توسط مدیر گزارش می‌شوند و باید با رسید بانکی تطبیق داده شوند." });
    }

    [HttpGet("order-groups")]
    public async Task<IActionResult> OrderGroups(CancellationToken ct) => Ok(await db.VendorOrderGroups.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.OrderId, OrderNumber = x.Order!.OrderNumber,
            x.VendorId, VendorName = x.Vendor!.StoreName, x.Status, x.GrossAmount, x.CommissionAmount, x.NetAmount, x.CreditedAtUtc })
        .Take(500).ToListAsync(ct));

    [HttpGet("vendors/{vendorId:int}/ledger")]
    public async Task<IActionResult> VendorLedger(int vendorId, CancellationToken ct)
    {
        if (!await db.Vendors.AnyAsync(x => x.Id == vendorId, ct)) return NotFound();
        return Ok(await db.VendorLedgerEntries.AsNoTracking().Where(x => x.VendorId == vendorId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(500)
            .Select(x => new { x.Id, x.Type, x.Amount, x.ReferenceType, x.ReferenceKey, x.Description, x.CreatedAtUtc }).ToListAsync(ct));
    }

    [HttpGet("payouts")]
    public async Task<IActionResult> Payouts(CancellationToken ct) => Ok(await db.VendorPayoutRequests.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.VendorId, VendorName = x.Vendor!.StoreName,
            x.Amount, x.Status, x.AdminNote, x.PaymentReference, x.CreatedAtUtc, x.ReviewedAtUtc, x.PaidAtUtc }).Take(500).ToListAsync(ct));

    [HttpPost("payouts/{id:long}/approve")]
    public async Task<IActionResult> Approve(long id, PayoutDecisionRequest request, CancellationToken ct)
    {
        if ((request.Note?.Length ?? 0) > 500) return BadRequest(new { message = "یادداشت بیش از حد طولانی است." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var payout = await db.VendorPayoutRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (payout is null) return NotFound();
        if (payout.Status != "Pending") return Conflict(new { message = "این درخواست در وضعیت قابل تأیید نیست." });
        payout.Status = "Approved"; payout.AdminNote = request.Note?.Trim(); payout.ReviewedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new { payout.Id, payout.Status, message = "درخواست برای پرداخت دستی تأیید شد؛ هنوز وجهی منتقل نشده است." });
    }

    [HttpPost("payouts/{id:long}/reject")]
    public async Task<IActionResult> Reject(long id, PayoutDecisionRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var payout = await db.VendorPayoutRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (payout is null) return NotFound();
        if (payout.Status != "Pending") return Conflict(new { message = "فقط درخواست در انتظار قابل رد است." });
        payout.Status = "Rejected"; payout.AdminNote = request.Note?.Trim(); payout.ReviewedAtUtc = DateTime.UtcNow;
        if (!await db.VendorLedgerEntries.AnyAsync(x => x.VendorId == payout.VendorId && x.ReferenceType == "PayoutRelease" && x.ReferenceKey == payout.Id.ToString(), ct))
            db.VendorLedgerEntries.Add(new VendorLedgerEntry { VendorId = payout.VendorId, Type = "PayoutRelease", Amount = payout.Amount,
                ReferenceType = "PayoutRelease", ReferenceKey = payout.Id.ToString(), Description = $"آزادسازی رزرو درخواست برداشت ردشده شماره {payout.Id}" });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { payout.Id, payout.Status });
    }

    [HttpPost("payouts/{id:long}/mark-paid")]
    public async Task<IActionResult> MarkPaid(long id, MarkPayoutPaidRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var reference = request.PaymentReference?.Trim();
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 120) return BadRequest(new { message = "شماره مرجع انتقال بانکی الزامی است." });
        var payout = await db.VendorPayoutRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (payout is null) return NotFound();
        if (payout.Status != "Approved") return Conflict(new { message = "ابتدا درخواست باید تأیید شود." });
        if (await db.VendorPayoutRequests.AnyAsync(x => x.Id != payout.Id && x.PaymentReference == reference, ct))
            return Conflict(new { message = "این شماره مرجع قبلاً برای درخواست دیگری ثبت شده است." });
        payout.Status = "Paid"; payout.PaymentReference = reference; payout.PaidAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        await posting.SyncAsync(null, null, ct);
        return Ok(new { payout.Id, payout.Status, payout.PaymentReference, message = "وضعیت پرداخت دستی ثبت شد؛ صحت انتقال باید با رسید بانکی کنترل شود." });
    }
}

public sealed record PayoutDecisionRequest(string? Note);
public sealed record MarkPayoutPaidRequest(string PaymentReference);
