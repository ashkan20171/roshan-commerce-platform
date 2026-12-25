using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/admin")]
public sealed class AdminOperationsController(RoshanDbContext db) : ControllerBase
{

    [HttpGet("audit-logs")]
    public async Task<IActionResult> AuditLogs(CancellationToken ct) => Ok(await db.AdminAuditLogs.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Take(250)
        .Select(x => new { x.Id, x.ActorCustomerId, x.ActorEmail, x.Action, x.Resource, x.StatusCode, x.CreatedAtUtc })
        .ToListAsync(ct));

    [HttpGet("payments")]
    public async Task<IActionResult> PaymentAttempts(CancellationToken ct) => Ok(await db.PaymentAttempts.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Take(250)
        .Select(x => new { x.Id, x.OrderId, x.CustomerId, x.Provider, x.Status, x.Amount, x.Currency, x.CreatedAtUtc })
        .ToListAsync(ct));

    [HttpGet("coupons")]
    public async Task<IActionResult> Coupons(CancellationToken ct) => Ok(await db.Coupons.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync(ct));

    [HttpPost("coupons")]
    public async Task<IActionResult> CreateCoupon(CouponRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Coupons.AnyAsync(x => x.Code == code, ct)) return Conflict(new { message = "کد تخفیف تکراری است." });
        if (request.DiscountType is not ("Percent" or "Fixed") || request.DiscountValue <= 0 ||
            (request.DiscountType == "Percent" && request.DiscountValue > 100) || request.MinimumOrderAmount < 0 ||
            request.UsageLimit is <= 0 || (request.StartsAtUtc.HasValue && request.ExpiresAtUtc.HasValue && request.ExpiresAtUtc <= request.StartsAtUtc))
            return BadRequest(new { message = "نوع، مقدار یا بازه زمانی تخفیف معتبر نیست." });
        var item = new Coupon { Code = code, DiscountType = request.DiscountType, DiscountValue = request.DiscountValue,
            MinimumOrderAmount = request.MinimumOrderAmount, StartsAtUtc = request.StartsAtUtc, ExpiresAtUtc = request.ExpiresAtUtc,
            UsageLimit = request.UsageLimit, IsActive = request.IsActive };
        db.Coupons.Add(item); await db.SaveChangesAsync(ct); return Ok(item);
    }

    [HttpPut("coupons/{id:int}")]
    public async Task<IActionResult> UpdateCoupon(int id, CouponRequest request, CancellationToken ct)
    {
        var item = await db.Coupons.FindAsync([id], ct); if (item is null) return NotFound();
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Coupons.AnyAsync(x => x.Id != id && x.Code == code, ct)) return Conflict(new { message = "کد تخفیف تکراری است." });
        if (request.DiscountType is not ("Percent" or "Fixed") || request.DiscountValue <= 0 ||
            (request.DiscountType == "Percent" && request.DiscountValue > 100) || request.MinimumOrderAmount < 0 ||
            request.UsageLimit is <= 0 || (request.StartsAtUtc.HasValue && request.ExpiresAtUtc.HasValue && request.ExpiresAtUtc <= request.StartsAtUtc)) return BadRequest();
        item.Code = code; item.DiscountType = request.DiscountType; item.DiscountValue = request.DiscountValue;
        item.MinimumOrderAmount = request.MinimumOrderAmount; item.StartsAtUtc = request.StartsAtUtc; item.ExpiresAtUtc = request.ExpiresAtUtc;
        item.UsageLimit = request.UsageLimit; item.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpDelete("coupons/{id:int}")]
    public async Task<IActionResult> DeleteCoupon(int id, CancellationToken ct)
    { var item = await db.Coupons.FindAsync([id], ct); if (item is null) return NotFound(); db.Coupons.Remove(item); await db.SaveChangesAsync(ct); return NoContent(); }

    [HttpPost("inventory/adjust")]
    public async Task<IActionResult> AdjustStock(StockAdjustmentRequest request, CancellationToken ct)
    {
        if (request.QuantityChange == 0 || string.IsNullOrWhiteSpace(request.Reason)) return BadRequest(new { message = "مقدار تغییر و علت الزامی است." });
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var product = await db.Products.FirstOrDefaultAsync(x => x.Id == request.ProductId, ct); if (product is null) return NotFound();
        if (await db.WarehouseStocks.AnyAsync(x => x.ProductId == product.Id, ct) || await db.VendorInventories.AnyAsync(x => x.ProductId == product.Id, ct)) return Conflict(new { message = "این محصول تحت کنترل انبار چندمکانی یا انبار فروشنده است؛ از عملیات اصلاح موجودی در مرکز مربوط استفاده کنید." });
        var next = product.StockQuantity + request.QuantityChange; if (next < 0) return Conflict(new { message = "موجودی نمی‌تواند منفی شود." });
        product.StockQuantity = next;
        db.StockMovements.Add(new StockMovement { ProductId = product.Id, QuantityChange = request.QuantityChange, BalanceAfter = next, Reason = request.Reason.Trim(), Reference = request.Reference?.Trim() });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct); return Ok(new { product.Id, product.Name, product.StockQuantity });
    }

    [HttpGet("inventory/movements")]
    public async Task<IActionResult> Movements(CancellationToken ct) => Ok(await db.StockMovements.AsNoTracking().Include(x => x.Product).OrderByDescending(x => x.CreatedAtUtc).Take(300)
        .Select(x => new { x.Id, x.ProductId, ProductName = x.Product!.Name, x.QuantityChange, x.BalanceAfter, x.Reason, x.Reference, x.CreatedAtUtc }).ToListAsync(ct));

    [HttpGet("reports/sales")]
    public async Task<IActionResult> SalesReport(DateTime? from, DateTime? to, CancellationToken ct)
    {
        var start = from?.Date ?? DateTime.UtcNow.Date.AddDays(-29); var end = (to?.Date ?? DateTime.UtcNow.Date).AddDays(1);
        var orders = db.Orders.AsNoTracking().Where(x => x.CreatedAtUtc >= start && x.CreatedAtUtc < end && new[] { "Paid", "Processing", "Shipped", "Delivered" }.Contains(x.Status));
        var daily = await orders.GroupBy(x => x.CreatedAtUtc.Date).OrderBy(x => x.Key).Select(g => new { Date = g.Key, Orders = g.Count(), Revenue = g.Sum(x => x.Total) }).ToListAsync(ct);
        return Ok(new { From = start, To = end.AddDays(-1), OrderCount = daily.Sum(x => x.Orders), Revenue = daily.Sum(x => x.Revenue), Daily = daily });
    }

    [HttpGet("returns")]
    public async Task<IActionResult> Returns(CancellationToken ct) => Ok(await db.ReturnRequests.AsNoTracking().Include(x => x.Order).Include(x => x.Customer)
        .OrderByDescending(x => x.CreatedAtUtc).Take(300).Select(x => new { x.Id, x.OrderId, OrderNumber = x.Order!.OrderNumber, CustomerName = x.Customer!.FullName, x.Reason, x.Status, x.CreatedAtUtc, x.AdminNote }).ToListAsync(ct));

    [HttpPatch("returns/{id:int}")]
    public async Task<IActionResult> UpdateReturn(int id, ReturnUpdateRequest request, CancellationToken ct)
    {
        if (!new[] { "Requested", "Approved", "Rejected", "Received" }.Contains(request.Status)) return BadRequest(new { message = "وضعیت مرجوعی معتبر نیست. ثبت بازپرداخت نهایی تا اتصال درگاه پرداخت غیرفعال است." });
        var item = await db.ReturnRequests.FindAsync([id], ct); if (item is null) return NotFound();
        item.Status = request.Status; item.AdminNote = request.AdminNote?.Trim(); await db.SaveChangesAsync(ct); return NoContent();
    }
}

public sealed record CouponRequest(string Code, string DiscountType, decimal DiscountValue, decimal? MinimumOrderAmount, DateTime? StartsAtUtc, DateTime? ExpiresAtUtc, int? UsageLimit, bool IsActive);
public sealed record StockAdjustmentRequest(int ProductId, int QuantityChange, string Reason, string? Reference);
public sealed record ReturnUpdateRequest(string Status, string? AdminNote);
