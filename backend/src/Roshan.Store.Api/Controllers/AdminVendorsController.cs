using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly")]
[Route("api/admin/vendors")]
public sealed class AdminVendorsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var vendors = await db.Vendors.AsNoTracking().Include(x => x.Customer).OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.StoreName, x.Slug, x.Description, x.Status, x.CommissionRate, x.AdminNote,
                x.CreatedAtUtc, x.ApprovedAtUtc, OwnerName = x.Customer!.FullName, OwnerEmail = x.Customer.Email })
            .ToListAsync(ct);
        return Ok(vendors);
    }

    [HttpGet("pending-products")]
    public async Task<IActionResult> PendingProducts(CancellationToken ct) => Ok(await db.Products.AsNoTracking()
        .Where(x => x.VendorId != null && x.VendorApprovalStatus == "Pending")
        .OrderBy(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Name, x.Slug, x.Price, x.StockQuantity, VendorName = x.Vendor!.StoreName, x.CreatedAtUtc })
        .ToListAsync(ct));

    [HttpPost("{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, VendorDecisionRequest request, CancellationToken ct)
    {
        var vendor = await db.Vendors.Include(x => x.Customer).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (vendor is null) return NotFound();
        if (vendor.Status == "Approved") return Conflict(new { message = "این فروشنده قبلاً تأیید شده است." });
        if (request.CommissionRate is < 0 or > 50) return BadRequest(new { message = "کمیسیون باید بین صفر تا ۵۰ درصد باشد." });
        vendor.Status = "Approved"; vendor.CommissionRate = request.CommissionRate;
        vendor.AdminNote = request.Note?.Trim(); vendor.ApprovedAtUtc = DateTime.UtcNow;
        if (vendor.Customer!.Role != "Admin") vendor.Customer.Role = "Vendor";
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "فروشنده تأیید شد. برای دریافت نقش جدید باید دوباره وارد حساب شود." });
    }

    [HttpPost("{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, VendorDecisionRequest request, CancellationToken ct)
    {
        var vendor = await db.Vendors.Include(x => x.Customer).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (vendor is null) return NotFound();
        vendor.Status = "Rejected"; vendor.AdminNote = request.Note?.Trim();
        if (vendor.Customer?.Role == "Vendor") vendor.Customer.Role = "Customer";
        var ownedProducts = await db.Products.Where(x => x.VendorId == vendor.Id).ToListAsync(ct);
        foreach (var product in ownedProducts) { product.IsActive = false; product.VendorApprovalStatus = "Rejected"; }
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "درخواست فروشندگی رد شد." });
    }

    [HttpPost("products/{productId:int}/approve")]
    public async Task<IActionResult> ApproveProduct(int productId, CancellationToken ct)
    {
        var product = await db.Products.Include(x => x.Vendor).FirstOrDefaultAsync(x => x.Id == productId && x.VendorId != null, ct);
        if (product is null) return NotFound();
        if (product.Vendor?.Status != "Approved") return Conflict(new { message = "ابتدا باید فروشنده تأیید شود." });
        product.VendorApprovalStatus = "Approved"; product.IsActive = true;
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "محصول تأیید و در فروشگاه منتشر شد." });
    }

    [HttpPost("products/{productId:int}/reject")]
    public async Task<IActionResult> RejectProduct(int productId, VendorProductDecisionRequest request, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(x => x.Id == productId && x.VendorId != null, ct);
        if (product is null) return NotFound();
        product.VendorApprovalStatus = "Rejected"; product.IsActive = false;
        await db.SaveChangesAsync(ct);
        return Ok(new { message = request.Note?.Trim() is { Length: > 0 } note ? $"محصول رد شد: {note}" : "محصول رد شد." });
    }
}

public sealed record VendorDecisionRequest(decimal CommissionRate = 10m, string? Note = null);
public sealed record VendorProductDecisionRequest(string? Note = null);
