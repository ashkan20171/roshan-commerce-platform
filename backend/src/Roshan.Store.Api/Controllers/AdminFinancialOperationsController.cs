using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/finance-operations")]
public sealed class AdminFinancialOperationsController(RoshanDbContext db, AccountingPostingService posting) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var refunds = await db.RefundRequests.AsNoTracking().GroupBy(x => x.Status)
            .Select(g => new { status = g.Key, count = g.Count(), amount = g.Sum(x => x.Amount) }).ToListAsync(ct);
        var reconciliations = await db.FinancialReconciliationRecords.AsNoTracking().GroupBy(x => x.Status)
            .Select(g => new { status = g.Key, count = g.Count(), amount = g.Sum(x => x.Amount) }).ToListAsync(ct);
        var payouts = await db.VendorPayoutRequests.AsNoTracking().GroupBy(x => x.Status)
            .Select(g => new { status = g.Key, count = g.Count(), amount = g.Sum(x => x.Amount) }).ToListAsync(ct);
        return Ok(new { refunds, reconciliations, vendorPayouts = payouts,
            unconfiguredPaymentAttempts = await db.PaymentAttempts.CountAsync(x => x.Status == "ProviderNotConfigured", ct),
            successfulPaymentAttempts = await db.PaymentAttempts.CountAsync(x => x.Status == "Succeeded" || x.Status == "Paid" || x.Status == "Completed", ct) });
    }

    [HttpGet("refunds")]
    public async Task<IActionResult> Refunds(CancellationToken ct) => Ok(await db.RefundRequests.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Take(500)
        .Select(x => new { x.Id, x.OrderId, OrderNumber = x.Order!.OrderNumber, CustomerName = x.Customer!.FullName,
            x.Amount, x.Currency, x.Reason, x.Status, x.AdminNote, x.ProviderRefundReference, x.CreatedAtUtc, x.RefundedAtUtc }).ToListAsync(ct));

    [HttpPut("refunds/{id:long}/review")]
    public async Task<IActionResult> ReviewRefund(long id, RefundReview request, CancellationToken ct)
    {
        if (request.Note?.Length > 1000 || request.Status is not ("Approved" or "Rejected" or "NeedMoreInfo"))
            return BadRequest(new { message = "وضعیت یا یادداشت بررسی معتبر نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var refund = await db.RefundRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (refund is null) return NotFound();
        if (refund.Status != "Requested" && refund.Status != "NeedMoreInfo") return Conflict(new { message = "این درخواست قبلاً بررسی نهایی شده است." });
        refund.Status = request.Status; refund.AdminNote = request.Note?.Trim(); refund.ReviewedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { refund.Id, refund.Status, message = request.Status == "Approved"
            ? "درخواست تأیید شد؛ هنوز هیچ وجهی بازپرداخت نشده است. پس از انجام واقعی بازپرداخت، مرجع ارائه‌دهنده را ثبت کنید."
            : "وضعیت بررسی درخواست به‌روزرسانی شد." });
    }

    [HttpPost("refunds/{id:long}/mark-refunded")]
    public async Task<IActionResult> MarkRefunded(long id, MarkRefundedRequest request, CancellationToken ct)
    {
        var reference = request.ProviderRefundReference?.Trim();
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 160)
            return BadRequest(new { message = "مرجع واقعی بازپرداخت ارائه‌دهنده الزامی است." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var refund = await db.RefundRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (refund is null) return NotFound();
        if (refund.Status != "Approved") return Conflict(new { message = "فقط درخواست تأییدشده قابل ثبت به‌عنوان بازپرداخت‌شده است." });
        if (await db.RefundRequests.AnyAsync(x => x.Id != id && x.ProviderRefundReference == reference, ct))
            return Conflict(new { message = "این مرجع بازپرداخت قبلاً استفاده شده است." });
        refund.ProviderRefundReference = reference; refund.Status = "Refunded"; refund.RefundedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        await posting.SyncAsync(null, null, ct);
        return Ok(new { refund.Id, refund.Status, refund.ProviderRefundReference,
            message = "مرجع بازپرداخت ثبت شد؛ این عملیات انتقال وجه انجام نمی‌دهد و ثبت آن باید پس از تأیید رسید واقعی ارائه‌دهنده باشد." });
    }

    [HttpGet("reconciliation")]
    public async Task<IActionResult> Reconciliation(CancellationToken ct) => Ok(await db.FinancialReconciliationRecords.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Take(1000).Select(x => new { x.Id, x.Provider, x.StatementReference,
            x.TransactionReference, x.Direction, x.Amount, x.Currency, x.Status, x.PaymentAttemptId, x.Note, x.CreatedAtUtc }).ToListAsync(ct));

    [HttpPost("reconciliation")]
    public async Task<IActionResult> AddStatementLine(AddStatementLine request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Provider) || request.Provider.Length > 80 ||
            string.IsNullOrWhiteSpace(request.StatementReference) || request.StatementReference.Length > 120 ||
            string.IsNullOrWhiteSpace(request.TransactionReference) || request.TransactionReference.Length > 160 ||
            request.Amount <= 0 || request.Amount > 10_000_000_000m || string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Length is not (3 or 5) ||
            request.Direction is not ("Incoming" or "Outgoing") || request.Note?.Length > 500)
            return BadRequest(new { message = "اطلاعات ردیف صورتحساب معتبر نیست." });
        var duplicate = await db.FinancialReconciliationRecords.AnyAsync(x => x.Provider == request.Provider.Trim() &&
            x.StatementReference == request.StatementReference.Trim() && x.TransactionReference == request.TransactionReference.Trim(), ct);
        if (duplicate) return Conflict(new { message = "این ردیف صورتحساب قبلاً وارد شده است." });
        var record = new FinancialReconciliationRecord { Provider = request.Provider.Trim(), StatementReference = request.StatementReference.Trim(),
            TransactionReference = request.TransactionReference.Trim(), Direction = request.Direction, Amount = decimal.Round(request.Amount, 2),
            Currency = request.Currency.ToUpperInvariant(), Note = request.Note?.Trim() };
        if (record.Direction == "Incoming")
        {
            var matches = await db.PaymentAttempts.Where(x => x.Provider == record.Provider && x.ProviderReference == record.TransactionReference &&
                x.Amount == record.Amount && x.Currency == record.Currency).Select(x => x.Id).Take(2).ToListAsync(ct);
            if (matches.Count == 1) { record.PaymentAttemptId = matches[0]; record.Status = "Matched"; record.MatchedAtUtc = DateTime.UtcNow; }
            else record.Status = matches.Count > 1 ? "Exception" : "Unmatched";
        }
        else record.Status = "Unmatched";
        db.FinancialReconciliationRecords.Add(record);
        await db.SaveChangesAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new { record.Id, record.Status, record.PaymentAttemptId,
            message = record.Status == "Matched" ? "ردیف با یک تلاش پرداخت دقیقاً منطبق شد." : "ردیف ثبت شد و برای بررسی دستی در صف تطبیق قرار گرفت." });
    }
}

public sealed record RefundReview(string Status, string? Note);
public sealed record MarkRefundedRequest(string ProviderRefundReference);
public sealed record AddStatementLine(string Provider, string StatementReference, string TransactionReference, string Direction, decimal Amount, string Currency, string? Note);
