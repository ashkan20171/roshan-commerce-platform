using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly")]
[Route("api/admin/vendor-operations")]
public sealed class AdminVendorOperationsController(RoshanDbContext db, AccountingPostingService posting) : ControllerBase
{
    [HttpGet("shipments")]
    public async Task<IActionResult> Shipments(CancellationToken ct) => Ok(await db.VendorShipments.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.VendorOrderGroupId, VendorName = x.VendorOrderGroup!.Vendor!.StoreName,
            OrderNumber = x.VendorOrderGroup!.Order!.OrderNumber, x.Provider, x.TrackingNumber, x.Status, x.CreatedAtUtc, x.ShippedAtUtc, x.DeliveredAtUtc }).ToListAsync(ct));

    [HttpPost("shipments/{groupId:int}/confirm-delivery")]
    public async Task<IActionResult> ConfirmDelivery(int groupId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var group = await db.VendorOrderGroups.Include(x => x.Order).FirstOrDefaultAsync(x => x.Id == groupId, ct);
        if (group is null) return NotFound();
        var shipment = await db.VendorShipments.FirstOrDefaultAsync(x => x.VendorOrderGroupId == groupId, ct);
        if (shipment is null || shipment.Status != "Delivered") return Conflict(new { message = "گزارش تحویل فروشنده ثبت نشده است." });
        if (group.CreditedAtUtc is null)
        {
            db.VendorLedgerEntries.Add(new Roshan.Store.Api.Models.VendorLedgerEntry { VendorId = group.VendorId, Type = "OrderCredit", Amount = group.NetAmount,
                ReferenceType = "VendorOrderGroup", ReferenceKey = group.Id.ToString(), Description = $"سهم فروشنده از سفارش {group.Order!.OrderNumber} پس از تأیید تحویل مرسوله" });
            group.CreditedAtUtc = DateTime.UtcNow;
        }
        group.Status = "Delivered";
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        await posting.SyncAsync(null, null, ct);
        return Ok(new { group.Id, group.Status, group.CreditedAtUtc, message = "تحویل مرسوله تأیید و سهم فروشنده ثبت شد." });
    }

    [HttpGet("returns")]
    public async Task<IActionResult> Returns(CancellationToken ct) => Ok(await db.VendorReturnCases.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.VendorOrderGroupId, VendorName = x.VendorOrderGroup!.Vendor!.StoreName,
            OrderNumber = x.VendorOrderGroup!.Order!.OrderNumber, x.Reason, x.Status, x.ResolutionNote, x.CreatedAtUtc }).ToListAsync(ct));

    [HttpPut("returns/{id:long}")]
    public async Task<IActionResult> ResolveReturn(long id, AdminReturnResolution request, CancellationToken ct)
    {
        var item = await db.VendorReturnCases.FirstOrDefaultAsync(x => x.Id == id, ct); if (item is null) return NotFound();
        if (request.Status is not ("Accepted" or "Rejected" or "NeedMoreInfo")) return BadRequest(new { message = "وضعیت نامعتبر است." });
        if (request.Note?.Length > 1000) return BadRequest(new { message = "یادداشت بیش از حد طولانی است." });
        item.Status = request.Status; item.ResolutionNote = request.Note?.Trim();
        if (request.Status is "Accepted" or "Rejected") item.ResolvedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.Status, item.ResolvedAtUtc, note = "این تصمیم به‌تنهایی تراکنش بازپرداخت ایجاد نمی‌کند." });
    }

    [HttpGet("kyc")]
    public async Task<IActionResult> Kyc(CancellationToken ct) => Ok(await db.VendorKycProfiles.AsNoTracking()
        .OrderByDescending(x => x.UpdatedAtUtc).Select(x => new { x.Id, x.VendorId, VendorName = db.Vendors.Where(v => v.Id == x.VendorId).Select(v => v.StoreName).FirstOrDefault(),
            x.LegalName, x.NationalOrBusinessId, x.ContactPhone, x.Status, x.AdminNote, x.UpdatedAtUtc, x.ReviewedAtUtc }).ToListAsync(ct));

    [HttpPut("kyc/{id:long}")]
    public async Task<IActionResult> ReviewKyc(long id, AdminKycReview request, CancellationToken ct)
    {
        var profile = await db.VendorKycProfiles.FirstOrDefaultAsync(x => x.Id == id, ct); if (profile is null) return NotFound();
        if (request.Status is not ("Approved" or "Rejected" or "NeedMoreInfo")) return BadRequest(new { message = "وضعیت بررسی نامعتبر است." });
        if (request.Note?.Length > 500) return BadRequest(new { message = "یادداشت بیش از حد طولانی است." });
        profile.Status = request.Status; profile.AdminNote = request.Note?.Trim(); profile.ReviewedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { profile.Id, profile.Status, profile.ReviewedAtUtc, message = "این بررسی داخلی است و جایگزین احراز هویت قانونی/سرویس تطبیق هویت نیست." });
    }

    [HttpPut("shipping-allocation/{groupId:int}")]
    public async Task<IActionResult> AllocateShipping(int groupId, ShippingAllocation request, CancellationToken ct)
    {
        if (request.Amount < 0 || request.Amount > 100_000_000m) return BadRequest(new { message = "هزینه ارسال تخصیصی معتبر نیست." });
        var group = await db.VendorOrderGroups.Include(x => x.Order).FirstOrDefaultAsync(x => x.Id == groupId, ct);
        if (group is null) return NotFound();
        var allocatedElsewhere = await db.VendorOrderGroups.Where(x => x.OrderId == group.OrderId && x.Id != groupId).SumAsync(x => (decimal?)x.ShippingAmount, ct) ?? 0m;
        if (allocatedElsewhere + request.Amount > group.Order!.ShippingCost) return Conflict(new { message = "مجموع هزینه‌های تخصیص‌یافته از هزینه ارسال سفارش بیشتر می‌شود." });
        group.ShippingAmount = request.Amount;
        await db.SaveChangesAsync(ct);
        return Ok(new { group.Id, group.ShippingAmount, orderShippingCost = group.Order.ShippingCost, remaining = group.Order.ShippingCost - allocatedElsewhere - request.Amount });
    }
}

public sealed record AdminReturnResolution(string Status, string? Note);
public sealed record AdminKycReview(string Status, string? Note);
public sealed record ShippingAllocation(decimal Amount);
