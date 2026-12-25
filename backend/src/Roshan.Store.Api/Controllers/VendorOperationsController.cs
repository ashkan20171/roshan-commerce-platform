using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Roles = "Vendor")]
[Route("api/vendors/operations")]
public sealed class VendorOperationsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("order-groups")]
    public async Task<IActionResult> OrderGroups(CancellationToken ct)
    {
        var vendor = await CurrentVendor(ct); if (vendor is null) return Forbid();
        return Ok(await db.VendorOrderGroups.AsNoTracking().Where(x => x.VendorId == vendor.Id)
            .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, OrderNumber = x.Order!.OrderNumber, x.Status, x.GrossAmount, x.ShippingAmount,
                TrackingNumber = db.VendorShipments.Where(s => s.VendorOrderGroupId == x.Id).Select(s => s.TrackingNumber).FirstOrDefault() }).ToListAsync(ct));
    }

    [HttpGet("shipments")]
    public async Task<IActionResult> Shipments(CancellationToken ct)
    {
        var vendor = await CurrentVendor(ct); if (vendor is null) return Forbid();
        var rows = await db.VendorShipments.AsNoTracking().Where(x => x.VendorOrderGroup!.VendorId == vendor.Id)
            .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.VendorOrderGroupId, OrderNumber = x.VendorOrderGroup!.Order!.OrderNumber,
                x.Provider, x.TrackingNumber, x.Status, x.Note, x.CreatedAtUtc, x.ShippedAtUtc, x.DeliveredAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPut("shipments/{groupId:int}")]
    public async Task<IActionResult> UpdateShipment(int groupId, ShipmentUpdate request, CancellationToken ct)
    {
        var vendor = await CurrentVendor(ct); if (vendor is null) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Provider) || request.Provider.Trim().Length > 80 || request.TrackingNumber?.Length > 120 || request.Note?.Length > 500)
            return BadRequest(new { message = "اطلاعات مرسوله معتبر نیست." });
        var group = await db.VendorOrderGroups.FirstOrDefaultAsync(x => x.Id == groupId && x.VendorId == vendor.Id, ct);
        if (group is null) return NotFound();
        if (group.Status is "PendingPayment" or "Cancelled") return Conflict(new { message = "برای این سفارش امکان ثبت مرسوله وجود ندارد." });
        if (group.Status == "Delivered") return Conflict(new { message = "مرسوله تحویل نهایی شده و امکان تغییر وضعیت آن وجود ندارد." });
        var status = request.Status?.Trim() ?? "Preparing";
        if (status is not ("Preparing" or "Shipped" or "Delivered")) return BadRequest(new { message = "وضعیت مرسوله نامعتبر است." });
        var shipment = await db.VendorShipments.FirstOrDefaultAsync(x => x.VendorOrderGroupId == groupId, ct);
        if (shipment is null) { shipment = new VendorShipment { VendorOrderGroupId = groupId }; db.VendorShipments.Add(shipment); }
        if (status == "Shipped" && string.IsNullOrWhiteSpace(request.TrackingNumber)) return BadRequest(new { message = "برای ارسال، کد رهگیری الزامی است." });
        if (status == "Delivered" && shipment.Status != "Shipped" && shipment.Status != "Delivered") return Conflict(new { message = "ابتدا مرسوله باید ارسال شود." });
        if (shipment.Status == "Delivered" && status != "Delivered") return Conflict(new { message = "وضعیت تحویل‌شده قابل بازگشت نیست." });
        if (shipment.Status == "Shipped" && status == "Preparing") return Conflict(new { message = "مرسوله ارسال‌شده را نمی‌توان به آماده‌سازی بازگرداند." });
        shipment.Provider = request.Provider.Trim(); shipment.TrackingNumber = request.TrackingNumber?.Trim() ?? "";
        shipment.Note = request.Note?.Trim(); shipment.Status = status;
        if (status == "Shipped") shipment.ShippedAtUtc ??= DateTime.UtcNow;
        if (status == "Delivered") { shipment.DeliveredAtUtc ??= DateTime.UtcNow; group.Status = "DeliveryReported"; }
        else if (status == "Shipped") group.Status = "Shipped";
        else group.Status = "Preparing";
        await db.SaveChangesAsync(ct);
        return Ok(new { shipment.Id, shipment.VendorOrderGroupId, shipment.Provider, shipment.TrackingNumber, shipment.Status, shipment.ShippedAtUtc, shipment.DeliveredAtUtc });
    }

    [HttpGet("returns")]
    public async Task<IActionResult> Returns(CancellationToken ct)
    {
        var vendor = await CurrentVendor(ct); if (vendor is null) return Forbid();
        return Ok(await db.VendorReturnCases.AsNoTracking().Where(x => x.VendorId == vendor.Id).OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.VendorOrderGroupId, OrderNumber = x.VendorOrderGroup!.Order!.OrderNumber, x.Reason, x.Status, x.ResolutionNote, x.CreatedAtUtc }).ToListAsync(ct));
    }

    [HttpPut("returns/{id:long}/review")]
    public async Task<IActionResult> ReviewReturn(long id, ReturnReview request, CancellationToken ct)
    {
        var vendor = await CurrentVendor(ct); if (vendor is null) return Forbid();
        var item = await db.VendorReturnCases.FirstOrDefaultAsync(x => x.Id == id && x.VendorId == vendor.Id, ct);
        if (item is null) return NotFound();
        if (item.Status != "Requested") return Conflict(new { message = "این درخواست قبلاً بررسی شده است." });
        if (request.Status is not ("Accepted" or "Rejected" or "NeedMoreInfo")) return BadRequest(new { message = "نتیجه بررسی نامعتبر است." });
        if (request.Note?.Length > 1000) return BadRequest(new { message = "یادداشت بیش از حد طولانی است." });
        item.Status = request.Status; item.ResolutionNote = request.Note?.Trim();
        if (request.Status is "Accepted" or "Rejected") item.ResolvedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { item.Id, item.Status, item.ResolutionNote, item.ResolvedAtUtc, note = "تأیید مرجوعی به‌تنهایی به معنی بازپرداخت وجه نیست." });
    }

    [HttpGet("kyc")]
    public async Task<IActionResult> Kyc(CancellationToken ct)
    {
        var vendor = await CurrentVendor(ct); if (vendor is null) return Forbid();
        var profile = await db.VendorKycProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.VendorId == vendor.Id, ct);
        return Ok(profile is null ? null : new { profile.LegalName, profile.NationalOrBusinessId, profile.ContactPhone, profile.Status, profile.AdminNote, profile.UpdatedAtUtc, profile.ReviewedAtUtc });
    }

    [HttpPut("kyc")]
    public async Task<IActionResult> SubmitKyc(KycSubmission request, CancellationToken ct)
    {
        var vendor = await CurrentVendor(ct); if (vendor is null) return Forbid();
        if (string.IsNullOrWhiteSpace(request.LegalName) || request.LegalName.Trim().Length > 160 || string.IsNullOrWhiteSpace(request.NationalOrBusinessId) || request.NationalOrBusinessId.Trim().Length > 80 || string.IsNullOrWhiteSpace(request.ContactPhone) || request.ContactPhone.Trim().Length > 30)
            return BadRequest(new { message = "نام حقوقی، شناسه و شماره تماس الزامی و باید معتبر باشند." });
        var profile = await db.VendorKycProfiles.FirstOrDefaultAsync(x => x.VendorId == vendor.Id, ct);
        if (profile is null) { profile = new VendorKycProfile { VendorId = vendor.Id }; db.VendorKycProfiles.Add(profile); }
        if (profile.Status == "Approved") return Conflict(new { message = "پرونده تأییدشده است؛ برای اصلاح اطلاعات با پشتیبانی تماس بگیرید." });
        profile.LegalName = request.LegalName.Trim(); profile.NationalOrBusinessId = request.NationalOrBusinessId.Trim();
        profile.ContactPhone = request.ContactPhone.Trim(); profile.Status = "Pending"; profile.AdminNote = null;
        profile.UpdatedAtUtc = DateTime.UtcNow; profile.ReviewedAtUtc = null;
        await db.SaveChangesAsync(ct);
        return Ok(new { profile.Status, profile.UpdatedAtUtc, message = "اطلاعات ثبت شد؛ احراز هویت واقعی پس از بررسی مدارک و تطبیق با سرویس معتبر انجام می‌شود." });
    }

    private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private Task<Vendor?> CurrentVendor(CancellationToken ct) => db.Vendors.FirstOrDefaultAsync(x => x.CustomerId == CustomerId && x.Status == "Approved", ct);
}

public sealed record ShipmentUpdate(string Provider, string? TrackingNumber, string? Status, string? Note);
public sealed record ReturnReview(string Status, string? Note);
public sealed record KycSubmission(string LegalName, string NationalOrBusinessId, string ContactPhone);
