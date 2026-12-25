using Microsoft.EntityFrameworkCore;
using System.Data;
using Roshan.Store.Api.Contracts;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Services;

public interface IOrderService
{
    Task<OrderDto> CreateAsync(int customerId, CreateOrderRequest request, CancellationToken cancellationToken);
}

public sealed class OrderService(RoshanDbContext db, IConfiguration configuration, IOrderNotificationService notifications) : IOrderService
{
    public async Task<OrderDto> CreateAsync(int customerId, CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var quantities = request.Items
            .GroupBy(x => x.ProductId)
            .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .OrderBy(x => x.ProductId)
            .ToList();

        if (quantities.Any(x => x.Quantity is < 1 or > 20))
            throw new InvalidOperationException("تعداد هر محصول باید بین ۱ تا ۲۰ باشد.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var ids = quantities.Select(x => x.ProductId).ToArray();
        var products = await db.Products
            .Include(p => p.Vendor)
            .Where(p => ids.Contains(p.Id) && p.IsActive && (p.VendorId == null || p.VendorApprovalStatus == "Approved"))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        if (products.Count != quantities.Count)
            throw new InvalidOperationException("یک یا چند محصول موجود یا فعال نیست.");

        foreach (var line in quantities)
        {
            var product = products[line.ProductId];
            if (product.StockQuantity < line.Quantity)
                throw new InvalidOperationException($"موجودی محصول «{product.Name}» کافی نیست.");
        }

        var items = new List<OrderItem>();
        var inventoryConsumptions = new List<(int WarehouseId, int ProductId, int Quantity, decimal UnitCost, int BalanceAfter)>();
        foreach (var line in quantities)
        {
            var product = products[line.ProductId];
            decimal costOfGoodsSnapshot = 0m;
            if (product.VendorId.HasValue)
            {
                var inventoryRows = await db.VendorInventories.Where(x => x.VendorId == product.VendorId.Value && x.ProductId == product.Id)
                    .OrderBy(x => x.Id).ToListAsync(cancellationToken);
                if (inventoryRows.Count > 0)
                {
                    var warehouseTotal = inventoryRows.Sum(x => x.Quantity);
                    if (warehouseTotal != product.StockQuantity)
                        throw new InvalidOperationException($"موجودی انبارهای فروشنده برای محصول «{product.Name}» با موجودی کاتالوگ همگام نیست؛ ابتدا موجودی را اصلاح کنید.");
                    if (warehouseTotal < line.Quantity) throw new InvalidOperationException($"موجودی انبارهای فروشنده برای محصول «{product.Name}» کافی نیست.");
                    var remaining = line.Quantity;
                    foreach (var inventory in inventoryRows)
                    {
                        var take = Math.Min(inventory.Quantity, remaining);
                        inventory.Quantity -= take;
                        inventory.UpdatedAtUtc = DateTime.UtcNow;
                        remaining -= take;
                        if (remaining == 0) break;
                    }
                }
            }
            else
            {
                var warehouseRows = await db.WarehouseStocks.Where(x => x.ProductId == product.Id).OrderBy(x => x.WarehouseId).ToListAsync(cancellationToken);
                if (warehouseRows.Count > 0)
                {
                    if (warehouseRows.Sum(x => x.Quantity) != product.StockQuantity)
                        throw new InvalidOperationException($"موجودی انبارهای محصول «{product.Name}» با موجودی کاتالوگ همگام نیست.");
                    var lots = await db.InventoryLots.Where(x => x.ProductId == product.Id && x.RemainingQuantity > 0).OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.Id).ToListAsync(cancellationToken);
                    if (lots.Sum(x => x.RemainingQuantity) != warehouseRows.Sum(x => x.Quantity))
                        throw new InvalidOperationException($"مجموع لایه‌های بهای تمام‌شده محصول «{product.Name}» با موجودی انبار همگام نیست.");
                    if (lots.Sum(x => x.RemainingQuantity) < line.Quantity)
                        throw new InvalidOperationException($"لایه‌های بهای تمام‌شده محصول «{product.Name}» با موجودی قابل فروش همخوانی ندارد.");
                    var remaining = line.Quantity;
                    foreach (var lot in lots)
                    {
                        if (remaining == 0) break;
                        var take = Math.Min(remaining, lot.RemainingQuantity);
                        var warehouse = warehouseRows.FirstOrDefault(x => x.WarehouseId == lot.WarehouseId);
                        if (warehouse is null || warehouse.Quantity < take)
                            throw new InvalidOperationException($"موجودی انبار محصول «{product.Name}» با لایه‌های بهای تمام‌شده همخوانی ندارد.");
                        lot.RemainingQuantity -= take; warehouse.Quantity -= take; warehouse.UpdatedAtUtc = DateTime.UtcNow;
                        remaining -= take; costOfGoodsSnapshot += take * lot.UnitCost;
                        inventoryConsumptions.Add((warehouse.WarehouseId, product.Id, take, lot.UnitCost, warehouse.Quantity));
                    }
                }
            }
            product.StockQuantity -= line.Quantity;
            db.StockMovements.Add(new StockMovement { ProductId = product.Id, QuantityChange = -line.Quantity,
                BalanceAfter = product.StockQuantity, Reason = "ثبت سفارش", Reference = null });
            items.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = line.Quantity,
                VendorId = product.VendorId,
                CommissionRateSnapshot = product.Vendor?.CommissionRate ?? 0m,
                VendorNetAmount = Math.Round(product.Price * line.Quantity * (1m - ((product.Vendor?.CommissionRate ?? 0m) / 100m)), 2, MidpointRounding.AwayFromZero),
                CostOfGoodsSnapshot = costOfGoodsSnapshot
            });
        }

        var subtotal = items.Sum(x => x.UnitPrice * x.Quantity);
        var freeShippingThreshold = configuration.GetValue<decimal>("Shipping:FreeShippingThreshold", 1500000m);
        var standardShippingFee = configuration.GetValue<decimal>("Shipping:StandardFee", 85000m);
        var shipping = subtotal >= freeShippingThreshold ? 0m : standardShippingFee;
        decimal discount = 0m;
        Coupon? coupon = null;
        if (!string.IsNullOrWhiteSpace(request.CouponCode))
        {
            var code = request.CouponCode.Trim().ToUpperInvariant();
            coupon = await db.Coupons.FirstOrDefaultAsync(x => x.Code == code && x.IsActive, cancellationToken);
            var now = DateTime.UtcNow;
            if (coupon is null || (coupon.StartsAtUtc.HasValue && coupon.StartsAtUtc > now) ||
                (coupon.ExpiresAtUtc.HasValue && coupon.ExpiresAtUtc < now) ||
                (coupon.UsageLimit.HasValue && coupon.UsageCount >= coupon.UsageLimit) ||
                (coupon.MinimumOrderAmount.HasValue && subtotal < coupon.MinimumOrderAmount.Value))
                throw new InvalidOperationException("کد تخفیف معتبر نیست یا شرایط استفاده از آن فراهم نیست.");
            discount = coupon.DiscountType == "Percent" ? subtotal * coupon.DiscountValue / 100m : coupon.DiscountValue;
            discount = Math.Min(subtotal, Math.Round(discount, 2, MidpointRounding.AwayFromZero));
            coupon.UsageCount++;
        }
        var remainingDiscount = discount;
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var lineGross = item.UnitPrice * item.Quantity;
            var allocatedDiscount = index == items.Count - 1
                ? remainingDiscount
                : Math.Min(remainingDiscount, Math.Min(lineGross, Math.Round(discount * lineGross / subtotal, 2, MidpointRounding.AwayFromZero)));
            item.LineDiscountAmount = allocatedDiscount;
            remainingDiscount -= allocatedDiscount;
            var discountedLine = lineGross - allocatedDiscount;
            var commissionRate = item.CommissionRateSnapshot;
            item.VendorNetAmount = Math.Round(discountedLine * (1m - commissionRate / 100m), 2, MidpointRounding.AwayFromZero);
        }

        var order = new Order
        {
            OrderNumber = $"RO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..25].ToUpperInvariant(),
            CustomerId = customerId,
            RecipientName = request.RecipientName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            ShippingAddress = request.ShippingAddress.Trim(),
            Subtotal = subtotal,
            ShippingCost = shipping,
            DiscountAmount = discount,
            CouponCode = coupon?.Code,
            Total = subtotal + shipping - discount,
            Items = items
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        var consumptionIndex = 0;
        foreach (var consumption in inventoryConsumptions)
        {
            db.InventoryTransactions.Add(new InventoryTransaction { WarehouseId = consumption.WarehouseId, ProductId = consumption.ProductId, Type = "Sale", QuantityDelta = -consumption.Quantity, BalanceAfter = consumption.BalanceAfter, UnitCost = consumption.UnitCost, ReferenceType = "Order", ReferenceKey = order.Id.ToString(), IdempotencyKey = $"order-sale:{order.Id}:{consumptionIndex++}" });
        }

        var vendorGroups = items.Where(x => x.VendorId.HasValue).GroupBy(x => x.VendorId!.Value);
        foreach (var group in vendorGroups)
        {
            var gross = group.Sum(x => x.UnitPrice * x.Quantity - x.LineDiscountAmount);
            var net = group.Sum(x => x.VendorNetAmount);
            db.VendorOrderGroups.Add(new VendorOrderGroup
            {
                OrderId = order.Id,
                VendorId = group.Key,
                Status = order.Status,
                GrossAmount = gross,
                CommissionAmount = gross - net,
                NetAmount = net
            });
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await notifications.SendOrderConfirmationAsync(order.Id, cancellationToken);

        return new OrderDto(order.Id, order.OrderNumber, order.CreatedAtUtc, order.Status,
            order.Subtotal, order.ShippingCost, order.Total, order.RecipientName,
            order.ShippingAddress, items.Select(x => new OrderItemDto(x.ProductId, x.ProductName, x.UnitPrice, x.Quantity)).ToList(),
            order.ShippingProvider, order.TrackingNumber, order.ShippedAtUtc, order.DeliveredAtUtc);
    }
}
