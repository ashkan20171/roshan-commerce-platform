using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Route("api/vendors")]
public sealed class VendorsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("store/{slug}")]
    public async Task<IActionResult> PublicStore(string slug, CancellationToken ct)
    {
        var vendor = await db.Vendors.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug && x.Status == "Approved", ct);
        if (vendor is null) return NotFound();
        var products = await db.Products.AsNoTracking().Where(x => x.VendorId == vendor.Id && x.IsActive && x.VendorApprovalStatus == "Approved")
            .OrderByDescending(x => x.IsFeatured).ThenByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.Name, x.Slug, x.Description, x.Price, x.CompareAtPrice, x.ImageUrl, x.StockQuantity, Category = x.Category!.Name })
            .ToListAsync(ct);
        return Ok(new { vendor.StoreName, vendor.Slug, vendor.Description, products });
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var customerId = CurrentCustomerId();
        var vendor = await db.Vendors.AsNoTracking().FirstOrDefaultAsync(x => x.CustomerId == customerId, ct);
        return vendor is null ? NotFound(new { message = "هنوز درخواست فروشندگی ثبت نکرده‌اید." }) : Ok(ToDto(vendor));
    }

    [Authorize]
    [HttpPost("apply")]
    public async Task<IActionResult> Apply(VendorApplicationRequest request, CancellationToken ct)
    {
        if (User.IsInRole("Admin")) return Forbid();
        var customerId = CurrentCustomerId();
        var existing = await db.Vendors.FirstOrDefaultAsync(x => x.CustomerId == customerId, ct);
        if (existing is not null && existing.Status != "Rejected")
            return Conflict(new { message = "برای این حساب قبلاً درخواست فروشندگی ثبت شده است." });
        if (string.IsNullOrWhiteSpace(request.StoreName) || string.IsNullOrWhiteSpace(request.Description))
            return BadRequest(new { message = "نام فروشگاه و توضیحات الزامی است." });
        var storeName = request.StoreName.Trim();
        if (storeName.Length is < 2 or > 120 || request.Description.Trim().Length > 1500)
            return BadRequest(new { message = "نام فروشگاه و توضیحات معتبر وارد کنید." });
        var baseSlug = Slugify(storeName);
        var slug = baseSlug;
        var suffix = 2;
        while (await db.Vendors.AnyAsync(x => x.Slug == slug, ct)) slug = $"{baseSlug}-{suffix++}";
        Vendor vendor;
        if (existing is null)
        {
            vendor = new Vendor { CustomerId = customerId, StoreName = storeName, Slug = slug, Description = request.Description.Trim() };
            db.Vendors.Add(vendor);
        }
        else
        {
            existing.StoreName = storeName; existing.Slug = slug; existing.Description = request.Description.Trim();
            existing.Status = "Pending"; existing.AdminNote = null; existing.CreatedAtUtc = DateTime.UtcNow;
            vendor = existing;
        }
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Me), ToDto(vendor));
    }

    [Authorize(Roles = "Vendor")]
    [HttpGet("products")]
    public async Task<IActionResult> Products(CancellationToken ct)
    {
        var vendor = await GetApprovedVendorAsync(ct);
        if (vendor is null) return Forbid();
        var products = await db.Products.AsNoTracking().Where(x => x.VendorId == vendor.Id)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new VendorProductDto(x.Id, x.Name, x.Slug, x.Price, x.StockQuantity, x.IsActive, x.VendorApprovalStatus, x.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(products);
    }

    [Authorize(Roles = "Vendor")]
    [HttpPost("products")]
    public async Task<IActionResult> SubmitProduct(VendorProductRequest request, CancellationToken ct)
    {
        var vendor = await GetApprovedVendorAsync(ct);
        if (vendor is null) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length is < 2 or > 180 ||
            string.IsNullOrWhiteSpace(request.Slug) || request.Slug.Trim().Length > 200 ||
            request.Price <= 0 || request.Price > 999999999m || (request.CompareAtPrice.HasValue && request.CompareAtPrice.Value < 0) ||
            request.StockQuantity is < 0 or > 1000000 || (request.Tone?.Length ?? 0) > 80 ||
            (request.Description?.Length ?? 0) > 3000 || (request.ImageUrl?.Length ?? 0) > 500 ||
            (request.ImageUrl is not null && !request.ImageUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase) &&
             (!Uri.TryCreate(request.ImageUrl, UriKind.Absolute, out var imageUri) || imageUri.Scheme != Uri.UriSchemeHttps)))
            return BadRequest(new { message = "اطلاعات محصول معتبر نیست." });
        if (!await db.Categories.AnyAsync(x => x.Id == request.CategoryId, ct)) return BadRequest(new { message = "دسته‌بندی معتبر نیست." });
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await db.Products.AnyAsync(x => x.Slug == slug, ct)) return Conflict(new { message = "این نشانی محصول قبلاً استفاده شده است." });
        var product = new Product
        {
            VendorId = vendor.Id, Name = request.Name.Trim(), Slug = slug,
            Description = request.Description?.Trim() ?? "", Price = request.Price,
            CompareAtPrice = request.CompareAtPrice, Tone = request.Tone?.Trim() ?? "",
            ImageUrl = request.ImageUrl, StockQuantity = request.StockQuantity,
            CategoryId = request.CategoryId, IsActive = false, IsFeatured = false,
            VendorApprovalStatus = "Pending"
        };
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        var mainWarehouse = await db.VendorWarehouses.FirstOrDefaultAsync(x => x.VendorId == vendor.Id && x.IsActive, ct);
        if (mainWarehouse is not null)
        {
            db.VendorInventories.Add(new VendorInventory { VendorId = vendor.Id, WarehouseId = mainWarehouse.Id, ProductId = product.Id, Quantity = product.StockQuantity });
            await db.SaveChangesAsync(ct);
        }
        return Created("/api/vendors/products", new { product.Id, product.Name, product.VendorApprovalStatus, message = "محصول برای بررسی مدیر ارسال شد." });
    }

    [Authorize(Roles = "Vendor")]
    [HttpGet("orders")]
    public async Task<IActionResult> Orders(CancellationToken ct)
    {
        var vendor = await GetApprovedVendorAsync(ct);
        if (vendor is null) return Forbid();
        var lines = await db.OrderItems.AsNoTracking().Where(x => x.VendorId == vendor.Id)
            .OrderByDescending(x => x.Order!.CreatedAtUtc)
            .Select(x => new VendorOrderLineDto(x.Order!.OrderNumber, x.Order.Status, x.Order.CreatedAtUtc,
                x.ProductName, x.Quantity, x.UnitPrice, x.UnitPrice * x.Quantity - x.LineDiscountAmount,
                x.CommissionRateSnapshot, x.VendorNetAmount))
            .Take(250).ToListAsync(ct);
        return Ok(lines);
    }

    [Authorize(Roles = "Vendor")]
    [HttpGet("summary")]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        var vendor = await GetApprovedVendorAsync(ct);
        if (vendor is null) return Forbid();
        var vendorLines = db.OrderItems.AsNoTracking().Where(x => x.VendorId == vendor.Id);
        var delivered = await vendorLines.Where(x => x.Order!.Status == "Delivered").SumAsync(x => (decimal?)x.VendorNetAmount, ct) ?? 0m;
        var inProgress = await vendorLines.Where(x => x.Order!.Status == "PendingPayment" || x.Order.Status == "Paid" || x.Order.Status == "Processing" || x.Order.Status == "Shipped")
            .SumAsync(x => (decimal?)x.VendorNetAmount, ct) ?? 0m;
        var products = await db.Products.CountAsync(x => x.VendorId == vendor.Id, ct);
        var orderLines = await vendorLines.CountAsync(ct);
        return Ok(new { products, orderLines, deliveredEarningsEstimate = delivered, inProgressEarningsEstimate = inProgress, commissionRate = vendor.CommissionRate, note = "مبالغ تخمینی‌اند؛ تسویه بانکی در این نسخه انجام نمی‌شود." });
    }

    private int CurrentCustomerId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private Task<Vendor?> GetApprovedVendorAsync(CancellationToken ct) => db.Vendors.FirstOrDefaultAsync(x => x.CustomerId == CurrentCustomerId() && x.Status == "Approved", ct);
    private static VendorDto ToDto(Vendor x) => new(x.Id, x.StoreName, x.Slug, x.Description, x.Status, x.CommissionRate, x.AdminNote, x.CreatedAtUtc, x.ApprovedAtUtc);
    private static string Slugify(string value)
    {
        var slug = string.Join('-', value.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(slug) ? $"vendor-{Guid.NewGuid():N}"[..15] : slug;
    }
}

public sealed record VendorApplicationRequest(string StoreName, string Description);
public sealed record VendorProductRequest(string Name, string Slug, string? Description, decimal Price, decimal? CompareAtPrice, string? Tone, string? ImageUrl, int StockQuantity, int CategoryId);
public sealed record VendorDto(int Id, string StoreName, string Slug, string Description, string Status, decimal CommissionRate, string? AdminNote, DateTime CreatedAtUtc, DateTime? ApprovedAtUtc);
public sealed record VendorProductDto(int Id, string Name, string Slug, decimal Price, int StockQuantity, bool IsActive, string ApprovalStatus, DateTime CreatedAtUtc);
public sealed record VendorOrderLineDto(string OrderNumber, string OrderStatus, DateTime CreatedAtUtc, string ProductName, int Quantity, decimal UnitPrice, decimal GrossAmount, decimal CommissionRate, decimal NetEstimate);
