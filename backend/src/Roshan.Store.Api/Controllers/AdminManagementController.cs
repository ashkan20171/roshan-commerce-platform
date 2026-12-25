using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Contracts;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Services;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/admin")]
public sealed class AdminManagementController(RoshanDbContext db, IHubContext<StoreRealtimeHub> hub, AccountingPostingService posting) : ControllerBase
{
    [HttpGet("products")]
    public async Task<IActionResult> Products(CancellationToken ct) => Ok(await db.Products.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Name, x.Slug, x.Description, x.Price,
            x.CompareAtPrice, x.Tone, x.ImageUrl, x.StockQuantity, x.IsActive, x.IsFeatured,
            x.CategoryId, Category = x.Category!.Name }).ToListAsync(ct));

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) => Ok(await db.Categories.AsNoTracking()
        .OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Slug, ProductCount = x.Products.Count }).ToListAsync(ct));

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(CategoryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim(); var slug = request.Slug.Trim().ToLowerInvariant();
        if (await db.Categories.AnyAsync(x => x.Slug == slug, ct)) return Conflict(new { message = "این نشانی قبلاً استفاده شده است." });
        var entity = new Category { Name = name, Slug = slug }; db.Categories.Add(entity); await db.SaveChangesAsync(ct);
        return Ok(new { entity.Id, entity.Name, entity.Slug, ProductCount = 0 });
    }

    [HttpPut("categories/{id:int}")]
    public async Task<IActionResult> UpdateCategory(int id, CategoryRequest request, CancellationToken ct)
    {
        var entity = await db.Categories.FindAsync([id], ct); if (entity is null) return NotFound();
        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await db.Categories.AnyAsync(x => x.Id != id && x.Slug == slug, ct)) return Conflict(new { message = "این نشانی قبلاً استفاده شده است." });
        entity.Name = request.Name.Trim(); entity.Slug = slug; await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken ct)
    {
        var entity = await db.Categories.FindAsync([id], ct); if (entity is null) return NotFound();
        if (await db.Products.AnyAsync(x => x.CategoryId == id, ct)) return Conflict(new { message = "ابتدا محصولات این دسته‌بندی را منتقل یا حذف کنید." });
        db.Categories.Remove(entity); await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct(ProductUpsertRequest request, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(x => x.Id == request.CategoryId, ct)) return BadRequest(new { message = "دسته‌بندی معتبر نیست." });
        if (await db.Products.AnyAsync(x => x.Slug == request.Slug, ct)) return Conflict(new { message = "شناسه محصول تکراری است." });
        var p = new Product(); Apply(p, request); db.Products.Add(p); await db.SaveChangesAsync(ct); return Ok(new { p.Id });
    }

    [HttpPut("products/{id:int}")]
    public async Task<IActionResult> UpdateProduct(int id, ProductUpsertRequest request, CancellationToken ct)
    {
        var p = await db.Products.FindAsync([id], ct); if (p is null) return NotFound();
        if (!await db.Categories.AnyAsync(x => x.Id == request.CategoryId, ct)) return BadRequest(new { message = "دسته‌بندی معتبر نیست." });
        if (await db.Products.AnyAsync(x => x.Id != id && x.Slug == request.Slug, ct)) return Conflict(new { message = "شناسه محصول تکراری است." });
        if (request.StockQuantity != p.StockQuantity && (await db.WarehouseStocks.AnyAsync(x => x.ProductId == id, ct) || await db.VendorInventories.AnyAsync(x => x.ProductId == id, ct)))
            return Conflict(new { message = "موجودی این محصول تحت کنترل انبار است؛ برای تغییر موجودی از گردش انبار استفاده کنید." });
        Apply(p, request); await db.SaveChangesAsync(ct); return NoContent();
    }

    [HttpGet("orders")]
    public async Task<IActionResult> Orders(CancellationToken ct) => Ok(await db.Orders.AsNoTracking().Include(x => x.Customer).Include(x => x.Items)
        .OrderByDescending(x => x.CreatedAtUtc).Take(250).Select(x => new { x.Id, x.OrderNumber, x.CreatedAtUtc,
            x.Status, x.Total, x.RecipientName, x.PhoneNumber, x.ShippingAddress, x.ShippingProvider, x.TrackingNumber, x.ShippedAtUtc, x.DeliveredAtUtc,
            CustomerName = x.Customer!.FullName, CustomerEmail = x.Customer.Email,
            Items = x.Items.Select(i => new { i.ProductName, i.Quantity, i.UnitPrice }) }).ToListAsync(ct));

    [HttpPatch("orders/{id:int}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, OrderStatusRequest request, CancellationToken ct)
    {
        string[] allowed = ["Processing", "Cancelled"];
        if (!allowed.Contains(request.Status, StringComparer.Ordinal))
            return BadRequest(new { message = "از این مسیر فقط آماده‌سازی یا لغو سفارش قابل ثبت است؛ وضعیت پرداخت و تحویل باید از مسیرهای اختصاصی تأیید شود." });
        var order = await db.Orders.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct); if (order is null) return NotFound();
        if (request.Status == "Processing" && order.Status != "Paid")
            return Conflict(new { message = "فقط سفارش پرداخت‌شده قابل انتقال به مرحله آماده‌سازی است." });
        if (order.Status == "Cancelled" && request.Status != "Cancelled")
            return Conflict(new { message = "سفارش لغوشده قابل بازگردانی نیست؛ سفارش جدید ثبت کنید." });
        if (request.Status == "Cancelled" && (order.Status is "Shipped" or "Delivered"))
            return Conflict(new { message = "سفارش ارسال‌شده یا تحویل‌شده از این مسیر قابل لغو نیست." });
        if (order.Status != "Cancelled" && request.Status == "Cancelled")
        {
            var items = order.Items.OrderBy(x => x.ProductId).ToList();
            var productIds = items.Select(x => x.ProductId).Distinct().ToArray();
            var products = await db.Products.Where(x => productIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
            foreach (var line in items)
            {
                var product = products[line.ProductId]; product.StockQuantity += line.Quantity;
                if (product.VendorId.HasValue)
                {
                    var inventory = await db.VendorInventories.Where(x => x.VendorId == product.VendorId.Value && x.ProductId == product.Id)
                        .OrderBy(x => x.Id).FirstOrDefaultAsync(ct);
                    if (inventory is not null) { inventory.Quantity += line.Quantity; inventory.UpdatedAtUtc = DateTime.UtcNow; }
                }
                else
                {
                    var warehouse = await db.WarehouseStocks.Where(x => x.ProductId == product.Id).OrderBy(x => x.WarehouseId).FirstOrDefaultAsync(ct);
                    if (warehouse is not null)
                    {
                        warehouse.Quantity += line.Quantity; warehouse.UpdatedAtUtc = DateTime.UtcNow;
                        var unitCost = line.Quantity > 0 ? line.CostOfGoodsSnapshot / line.Quantity : 0m;
                        db.InventoryLots.Add(new InventoryLot { WarehouseId = warehouse.WarehouseId, ProductId = product.Id, OriginalQuantity = line.Quantity, RemainingQuantity = line.Quantity, UnitCost = unitCost });
                        db.InventoryTransactions.Add(new InventoryTransaction { WarehouseId = warehouse.WarehouseId, ProductId = product.Id, Type = "OrderCancellation", QuantityDelta = line.Quantity, BalanceAfter = warehouse.Quantity, UnitCost = unitCost, ReferenceType = "Order", ReferenceKey = order.Id.ToString(), IdempotencyKey = $"order-cancel:{order.Id}:{line.Id}" });
                    }
                }
                db.StockMovements.Add(new StockMovement { ProductId = product.Id, QuantityChange = line.Quantity,
                    BalanceAfter = product.StockQuantity, Reason = "لغو سفارش", Reference = order.OrderNumber });
            }
        }
        var previousStatus = order.Status;
        order.Status = request.Status;
        var vendorGroups = await db.VendorOrderGroups.Where(x => x.OrderId == order.Id).ToListAsync(ct);
        foreach (var group in vendorGroups) group.Status = request.Status;
        if (previousStatus != request.Status)
            db.CustomerNotifications.Add(new CustomerNotification { CustomerId = order.CustomerId, Title = "به‌روزرسانی سفارش", Body = $"وضعیت سفارش {order.OrderNumber} به‌روزرسانی شد: {request.Status}", Type = "Order", Link = "/account" });
        await db.SaveChangesAsync(ct);
        await hub.Clients.Group($"customer:{order.CustomerId}").SendAsync("customer.notification", new { title = "به‌روزرسانی سفارش", body = $"وضعیت سفارش {order.OrderNumber} تغییر کرد.", type = "Order", link = "/account" }, ct);
        return NoContent();
    }


    [HttpPatch("orders/{id:int}/shipment")]
    public async Task<IActionResult> UpdateShipment(int id, ShipmentUpdateRequest request, CancellationToken ct)
    {
        var provider = request.Provider?.Trim();
        var tracking = request.TrackingNumber?.Trim();
        if (string.IsNullOrWhiteSpace(provider) || provider.Length > 80 ||
            string.IsNullOrWhiteSpace(tracking) || tracking.Length > 120)
            return BadRequest(new { message = "نام شرکت حمل‌ونقل و کد رهگیری معتبر الزامی است." });

        var order = await db.Orders.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (order is null) return NotFound();
        if (order.Status is not ("Paid" or "Processing" or "Shipped"))
            return Conflict(new { message = "فقط سفارش پرداخت‌شده یا در حال آماده‌سازی قابل ثبت مرسوله است." });
        if (await db.Orders.AnyAsync(x => x.Id != id && x.TrackingNumber == tracking, ct))
            return Conflict(new { message = "این کد رهگیری قبلاً برای سفارش دیگری ثبت شده است." });

        order.ShippingProvider = provider;
        order.TrackingNumber = tracking;
        order.Status = "Shipped";
        order.ShippedAtUtc ??= DateTime.UtcNow;
        var vendorGroups = await db.VendorOrderGroups.Where(x => x.OrderId == order.Id).ToListAsync(ct);
        foreach (var group in vendorGroups) group.Status = "Shipped";
        db.CustomerNotifications.Add(new CustomerNotification { CustomerId = order.CustomerId, Title = "سفارش ارسال شد", Body = $"سفارش {order.OrderNumber} با {provider} ارسال شد. کد رهگیری: {tracking}", Type = "Shipment", Link = "/account" });
        await db.SaveChangesAsync(ct);
        await hub.Clients.Group($"customer:{order.CustomerId}").SendAsync("customer.notification", new { title = "سفارش ارسال شد", body = $"سفارش {order.OrderNumber} ارسال شد.", type = "Shipment", link = "/account" }, ct);
        return Ok(new { order.Id, order.Status, order.ShippingProvider, order.TrackingNumber, order.ShippedAtUtc });
    }

    [HttpPatch("orders/{id:int}/delivered")]
    public async Task<IActionResult> MarkDelivered(int id, CancellationToken ct)
    {
        await using var deliveryTransaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var order = await db.Orders.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (order is null) return NotFound();
        if (order.Status != "Shipped" || string.IsNullOrWhiteSpace(order.TrackingNumber))
            return Conflict(new { message = "فقط سفارش دارای مرسوله ثبت‌شده قابل تحویل است." });
        order.Status = "Delivered";
        order.DeliveredAtUtc = DateTime.UtcNow;
        var vendorGroups = await db.VendorOrderGroups.Where(x => x.OrderId == order.Id).ToListAsync(ct);
        foreach (var group in vendorGroups)
        {
            group.Status = "Delivered";
            if (!await db.VendorLedgerEntries.AnyAsync(x => x.VendorId == group.VendorId && x.ReferenceType == "VendorOrderGroup" && x.ReferenceKey == group.Id.ToString(), ct))
            {
                db.VendorLedgerEntries.Add(new VendorLedgerEntry
                {
                    VendorId = group.VendorId,
                    Type = "OrderCredit",
                    Amount = group.NetAmount,
                    ReferenceType = "VendorOrderGroup",
                    ReferenceKey = group.Id.ToString(),
                    Description = $"سهم فروشنده از سفارش {order.OrderNumber} پس از تحویل"
                });
                group.CreditedAtUtc = DateTime.UtcNow;
            }
        }
        db.CustomerNotifications.Add(new CustomerNotification { CustomerId = order.CustomerId, Title = "سفارش تحویل شد", Body = $"سفارش {order.OrderNumber} با موفقیت تحویل‌شده ثبت شد.", Type = "Order", Link = "/account" });
        var referral = await db.CustomerReferrals.FirstOrDefaultAsync(x => x.ReferredCustomerId == order.CustomerId && x.Status == "PendingQualification", ct);
        if (referral is not null)
        {
            const long reward = 50_000;
            db.WalletTransactions.Add(new WalletTransaction { CustomerId = referral.ReferrerCustomerId, AmountDelta = reward, Type = "ReferralReward", Description = "پاداش دعوت دوست پس از تکمیل سفارش", Reference = $"REFERRAL-OWNER-{referral.Id}" });
            db.WalletTransactions.Add(new WalletTransaction { CustomerId = referral.ReferredCustomerId, AmountDelta = reward, Type = "ReferralWelcome", Description = "اعتبار خوش‌آمدگویی با دعوت دوستان", Reference = $"REFERRAL-NEW-{referral.Id}" });
            referral.Status = "Qualified";
            db.CustomerNotifications.Add(new CustomerNotification { CustomerId = referral.ReferrerCustomerId, Title = "پاداش دعوت فعال شد", Body = "دوست دعوت‌شده سفارش خود را تحویل گرفت؛ اعتبار به کیف پول شما اضافه شد.", Type = "Referral", Link = "/account" });
            db.CustomerNotifications.Add(new CustomerNotification { CustomerId = referral.ReferredCustomerId, Title = "اعتبار خوش‌آمدگویی", Body = "سفارش اول شما تحویل شد؛ اعتبار خوش‌آمدگویی به کیف پول اضافه شد.", Type = "Referral", Link = "/account" });
        }
        await db.SaveChangesAsync(ct);
        await deliveryTransaction.CommitAsync(ct);
        await posting.SyncAsync(null, null, ct);
        await hub.Clients.Group($"customer:{order.CustomerId}").SendAsync("customer.notification", new { title = "سفارش تحویل شد", body = $"سفارش {order.OrderNumber} تحویل شد.", type = "Order", link = "/account" }, ct);
        return NoContent();
    }

    [HttpGet("customers")]
    public async Task<IActionResult> Customers(CancellationToken ct) => Ok(await db.Customers.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.FullName, x.Email, x.Role, x.CreatedAtUtc, OrderCount = x.Orders.Count }).ToListAsync(ct));

    private static void Apply(Product p, ProductUpsertRequest r)
    {
        p.Name = r.Name.Trim(); p.Slug = r.Slug.Trim().ToLowerInvariant(); p.Description = r.Description?.Trim() ?? "";
        p.Price = r.Price; p.CompareAtPrice = r.CompareAtPrice; p.Tone = r.Tone?.Trim() ?? "";
        p.ImageUrl = r.ImageUrl; p.StockQuantity = r.StockQuantity; p.IsActive = r.IsActive;
        p.IsFeatured = r.IsFeatured; p.CategoryId = r.CategoryId;
    }
}

public sealed record CategoryRequest([System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(100, MinimumLength = 2)] string Name, [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(120, MinimumLength = 2)] string Slug);
public sealed record OrderStatusRequest([System.ComponentModel.DataAnnotations.Required] string Status);
public sealed record ShipmentUpdateRequest(string Provider, string TrackingNumber);
