using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/supply-chain")]
public sealed class AdminSupplyChainController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var products = await db.Products.AsNoTracking().CountAsync(ct);
        var warehouses = await db.StoreWarehouses.AsNoTracking().CountAsync(x => x.IsActive, ct);
        var suppliers = await db.Suppliers.AsNoTracking().CountAsync(x => x.IsActive, ct);
        var openOrders = await db.PurchaseOrders.AsNoTracking().CountAsync(x => x.Status == "Draft" || x.Status == "Ordered" || x.Status == "PartiallyReceived", ct);
        var inventoryValue = await db.InventoryLots.AsNoTracking().Where(x => x.RemainingQuantity > 0).SumAsync(x => (decimal?)(x.RemainingQuantity * x.UnitCost), ct) ?? 0m;
        return Ok(new { products, warehouses, suppliers, openPurchaseOrders = openOrders, inventoryValueToman = inventoryValue });
    }

    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses(CancellationToken ct) => Ok(await db.StoreWarehouses.AsNoTracking().OrderBy(x => x.Name).Select(x => new { x.Id, x.Code, x.Name, x.Address, x.IsActive }).ToListAsync(ct));

    [HttpPost("warehouses")]
    public async Task<IActionResult> CreateWarehouse(WarehouseRequest request, CancellationToken ct)
    {
        var code = request.Code?.Trim().ToUpperInvariant() ?? ""; var name = request.Name?.Trim() ?? ""; var address = request.Address?.Trim() ?? "";
        if (code.Length is < 2 or > 24 || name.Length is < 2 or > 120 || address.Length > 500) return BadRequest(new { message = "اطلاعات انبار معتبر نیست." });
        if (await db.StoreWarehouses.AnyAsync(x => x.Code == code, ct)) return Conflict(new { message = "کد انبار تکراری است." });
        var warehouse = new StoreWarehouse { Code = code, Name = name, Address = address };
        db.StoreWarehouses.Add(warehouse); await db.SaveChangesAsync(ct);
        return Created($"api/admin/supply-chain/warehouses/{warehouse.Id}", new { warehouse.Id, warehouse.Code, warehouse.Name, warehouse.Address });
    }

    [HttpGet("suppliers")]
    public async Task<IActionResult> Suppliers(CancellationToken ct) => Ok(await db.Suppliers.AsNoTracking().OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.EconomicCode, x.Phone, x.Email, x.Address, x.IsActive }).ToListAsync(ct));

    [HttpPost("suppliers")]
    public async Task<IActionResult> CreateSupplier(SupplierRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? ""; var address = request.Address?.Trim() ?? "";
        if (name.Length is < 2 or > 180 || address.Length > 500 || (request.Email?.Length ?? 0) > 254 || (request.Phone?.Length ?? 0) > 30) return BadRequest(new { message = "اطلاعات تأمین‌کننده معتبر نیست." });
        var supplier = new Supplier { Name = name, EconomicCode = request.EconomicCode?.Trim(), Phone = request.Phone?.Trim(), Email = request.Email?.Trim(), Address = address };
        db.Suppliers.Add(supplier); await db.SaveChangesAsync(ct);
        return Created($"api/admin/supply-chain/suppliers/{supplier.Id}", new { supplier.Id, supplier.Name });
    }

    [HttpGet("purchase-orders")]
    public async Task<IActionResult> PurchaseOrders(CancellationToken ct) => Ok(await db.PurchaseOrders.AsNoTracking().Include(x => x.Supplier).Include(x => x.Warehouse).Include(x => x.Lines).OrderByDescending(x => x.CreatedAtUtc).Take(200)
        .Select(x => new { x.Id, x.Number, supplier = x.Supplier!.Name, warehouse = x.Warehouse!.Name, x.Status, x.Currency, x.Subtotal, x.ReceivedTotal, x.CreatedAtUtc, lines = x.Lines.Select(l => new { l.Id, l.ProductId, product = l.Product!.Name, l.Quantity, l.ReceivedQuantity, l.UnitCost, l.LineTotal }) }).ToListAsync(ct));

    [HttpPost("purchase-orders")]
    public async Task<IActionResult> CreatePurchaseOrder(PurchaseOrderRequest request, CancellationToken ct)
    {
        if (request.SupplierId <= 0 || request.WarehouseId <= 0 || request.Lines is null || request.Lines.Count == 0 || request.Lines.Count > 100 || request.Currency != "TOMAN") return BadRequest(new { message = "تأمین‌کننده، انبار، ردیف‌ها و ارز تومان الزامی است." });
        if (!await db.Suppliers.AnyAsync(x => x.Id == request.SupplierId && x.IsActive, ct) || !await db.StoreWarehouses.AnyAsync(x => x.Id == request.WarehouseId && x.IsActive, ct)) return BadRequest(new { message = "تأمین‌کننده یا انبار فعال پیدا نشد." });
        var ids = request.Lines.Select(x => x.ProductId).Distinct().ToArray();
        if (ids.Length != request.Lines.Count || await db.Products.CountAsync(x => ids.Contains(x.Id) && x.VendorId == null, ct) != ids.Length || request.Lines.Any(x => x.Quantity <= 0 || x.Quantity > 1000000 || x.UnitCost <= 0 || x.UnitCost > 100000000000m)) return BadRequest(new { message = "ردیف‌های سفارش خرید معتبر نیستند." });
        var order = new PurchaseOrder { Number = $"PO-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..32], SupplierId = request.SupplierId, WarehouseId = request.WarehouseId, Note = request.Note?.Trim(), Currency = "TOMAN" };
        foreach (var line in request.Lines) { var total = decimal.Round(line.Quantity * line.UnitCost, 2); order.Lines.Add(new PurchaseOrderLine { ProductId = line.ProductId, Quantity = line.Quantity, UnitCost = decimal.Round(line.UnitCost, 2), LineTotal = total }); order.Subtotal += total; }
        db.PurchaseOrders.Add(order); await db.SaveChangesAsync(ct);
        return Created($"api/admin/supply-chain/purchase-orders/{order.Id}", new { order.Id, order.Number, order.Status, order.Subtotal });
    }

    [HttpPost("purchase-orders/{id:long}/receive")]
    public async Task<IActionResult> ReceivePurchaseOrder(long id, ReceiveRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var order = await db.PurchaseOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (order is null) return NotFound();
        if (order.Status is "Received" or "Cancelled" || order.Currency != "TOMAN") return Conflict(new { message = "این سفارش قابل دریافت نیست." });
        var remaining = order.Lines.Sum(x => x.Quantity - x.ReceivedQuantity);
        if (remaining <= 0) return Conflict(new { message = "مقدار باقی‌مانده‌ای برای دریافت وجود ندارد." });
        var receiptKey = string.IsNullOrWhiteSpace(request.ReceiptReference) ? $"receipt-{id}-{Guid.NewGuid():N}" : request.ReceiptReference.Trim();
        if (receiptKey.Length > 50) return BadRequest(new { message = "مرجع رسید بیش از حد طولانی است." });
        var idempotency = $"po-receive:{id}:{receiptKey}";
        if (await db.InventoryTransactions.AnyAsync(x => x.IdempotencyKey == idempotency, ct)) return Conflict(new { message = "این رسید قبلاً ثبت شده است." });
        var warehouseId = order.WarehouseId;
        decimal receivedValue = 0;
        foreach (var line in order.Lines.Where(x => x.ReceivedQuantity < x.Quantity))
        {
            var qty = line.Quantity - line.ReceivedQuantity;
            var product = await db.Products.FirstAsync(x => x.Id == line.ProductId, ct);
            var allWarehouseQuantity = await db.WarehouseStocks.Where(x => x.ProductId == line.ProductId).SumAsync(x => (int?)x.Quantity, ct) ?? 0;
            if (allWarehouseQuantity != product.StockQuantity) return Conflict(new { message = $"مجموع موجودی انبارهای محصول «{product.Name}» با کاتالوگ همگام نیست." });
            var hasWarehouseBalance = await db.WarehouseStocks.AnyAsync(x => x.ProductId == line.ProductId, ct);
            if (!hasWarehouseBalance && product.StockQuantity > 0)
                return Conflict(new { message = $"برای محصول «{product.Name}» ابتدا موجودی افتتاحیه و بهای آن را در انبار ثبت کنید." });
            var stock = await db.WarehouseStocks.FirstOrDefaultAsync(x => x.WarehouseId == warehouseId && x.ProductId == line.ProductId, ct);
            if (stock is null) { stock = new WarehouseStock { WarehouseId = warehouseId, ProductId = line.ProductId, Quantity = 0 }; db.WarehouseStocks.Add(stock); }
            else if (await db.InventoryLots.Where(x => x.WarehouseId == warehouseId && x.ProductId == line.ProductId).SumAsync(x => x.RemainingQuantity, ct) != stock.Quantity)
                return Conflict(new { message = $"لایه‌های بهای موجودی محصول «{product.Name}» با موجودی انبار همگام نیست." });
            stock.Quantity += qty; stock.UpdatedAtUtc = DateTime.UtcNow;
            product.StockQuantity += qty;
            db.InventoryLots.Add(new InventoryLot { WarehouseId = warehouseId, ProductId = line.ProductId, PurchaseOrderLineId = line.Id, OriginalQuantity = qty, RemainingQuantity = qty, UnitCost = line.UnitCost });
            db.InventoryTransactions.Add(new InventoryTransaction { WarehouseId = warehouseId, ProductId = line.ProductId, Type = "Receipt", QuantityDelta = qty, BalanceAfter = stock.Quantity, UnitCost = line.UnitCost, ReferenceType = "PurchaseOrder", ReferenceKey = id.ToString(), IdempotencyKey = $"{idempotency}:{line.Id}" });
            line.ReceivedQuantity += qty; receivedValue += qty * line.UnitCost;
        }
        order.ReceivedTotal += receivedValue; order.ReceivedAtUtc = DateTime.UtcNow;
        order.Status = order.Lines.All(x => x.ReceivedQuantity == x.Quantity) ? "Received" : "PartiallyReceived";
        await db.SaveChangesAsync(ct);
        var periodOpen = await db.FiscalPeriods.AnyAsync(x => x.Status == "Open" && x.StartsOn <= DateTime.UtcNow.Date && x.EndsOn >= DateTime.UtcNow.Date, ct);
        if (periodOpen && receivedValue > 0)
        {
            var inventory = await EnsureAccount("1300", "موجودی کالا", "Asset", ct);
            var payable = await EnsureAccount("2100", "حساب‌های پرداختنی تأمین‌کنندگان", "Liability", ct);
            var entryKey = $"purchase-receipt:{id}:{receiptKey}";
            if (!await db.JournalEntries.AnyAsync(x => x.IdempotencyKey == entryKey, ct))
            {
                db.JournalEntries.Add(new JournalEntry { EntryNumber = $"AUTO-PO-{id}-{Guid.NewGuid():N}"[..32], EntryDate = DateTime.UtcNow.Date, Description = $"رسید خرید {order.Number}", Status = "Posted", SourceType = "PurchaseReceipt", SourceReference = order.Number, IdempotencyKey = entryKey, CreatedBy = "system:supply-chain", PostedAtUtc = DateTime.UtcNow, Lines = [new JournalLine { AccountId = inventory, Debit = receivedValue, Credit = 0, Memo = "افزایش موجودی کالا" }, new JournalLine { AccountId = payable, Debit = 0, Credit = receivedValue, Memo = "بدهی به تأمین‌کننده" }] });
                await db.SaveChangesAsync(ct);
            }
        }
        await tx.CommitAsync(ct);
        return Ok(new { order.Id, order.Number, order.Status, receivedValue, order.ReceivedTotal, accountingPosted = periodOpen, message = periodOpen ? "رسید انبار و سند حسابداری ثبت شد." : "رسید انبار ثبت شد؛ به دلیل نبود دوره مالی باز، سند حسابداری معوق است." });
    }

    [HttpPost("opening-balances")]
    public async Task<IActionResult> SetOpeningBalance(OpeningBalanceRequest request, CancellationToken ct)
    {
        if (request.WarehouseId <= 0 || request.ProductId <= 0 || request.Quantity <= 0 || request.Quantity > 1000000 || request.UnitCost <= 0 || request.UnitCost > 100000000000m)
            return BadRequest(new { message = "انبار، محصول، تعداد و بهای واحد معتبر الزامی است." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var warehouse = await db.StoreWarehouses.FirstOrDefaultAsync(x => x.Id == request.WarehouseId && x.IsActive, ct);
        var product = await db.Products.FirstOrDefaultAsync(x => x.Id == request.ProductId && x.VendorId == null, ct);
        if (warehouse is null || product is null) return BadRequest(new { message = "انبار یا محصول متعلق به فروشگاه پیدا نشد." });
        if (product.StockQuantity != request.Quantity) return Conflict(new { message = "تعداد افتتاحیه باید دقیقاً با موجودی فعلی کاتالوگ برابر باشد." });
        if (await db.WarehouseStocks.AnyAsync(x => x.ProductId == product.Id, ct) || await db.InventoryLots.AnyAsync(x => x.ProductId == product.Id, ct))
            return Conflict(new { message = "برای این محصول قبلاً موجودی انبار یا لایه بهای تمام‌شده ثبت شده است." });
        var cost = decimal.Round(request.UnitCost, 2);
        db.WarehouseStocks.Add(new WarehouseStock { WarehouseId = warehouse.Id, ProductId = product.Id, Quantity = request.Quantity });
        db.InventoryLots.Add(new InventoryLot { WarehouseId = warehouse.Id, ProductId = product.Id, OriginalQuantity = request.Quantity, RemainingQuantity = request.Quantity, UnitCost = cost });
        db.InventoryTransactions.Add(new InventoryTransaction { WarehouseId = warehouse.Id, ProductId = product.Id, Type = "OpeningBalance", QuantityDelta = request.Quantity, BalanceAfter = request.Quantity, UnitCost = cost, ReferenceType = "OpeningBalance", ReferenceKey = product.Id.ToString(), IdempotencyKey = $"opening:{warehouse.Id}:{product.Id}" });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { warehouseId = warehouse.Id, productId = product.Id, request.Quantity, unitCost = cost, value = request.Quantity * cost });
    }

    [HttpPost("inventory/adjust")]
    public async Task<IActionResult> AdjustInventory(InventoryAdjustmentRequest request, CancellationToken ct)
    {
        if (request.WarehouseId <= 0 || request.ProductId <= 0 || request.QuantityChange == 0 || Math.Abs((long)request.QuantityChange) > 1000000 || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 200)
            return BadRequest(new { message = "انبار، محصول، مقدار تغییر و علت معتبر الزامی است." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var warehouse = await db.StoreWarehouses.FirstOrDefaultAsync(x => x.Id == request.WarehouseId && x.IsActive, ct);
        var product = await db.Products.FirstOrDefaultAsync(x => x.Id == request.ProductId && x.VendorId == null, ct);
        if (warehouse is null || product is null) return BadRequest(new { message = "انبار یا محصول متعلق به فروشگاه پیدا نشد." });
        var catalogWarehouseTotal = await db.WarehouseStocks.Where(x => x.ProductId == product.Id).SumAsync(x => (int?)x.Quantity, ct) ?? 0;
        if (catalogWarehouseTotal != product.StockQuantity) return Conflict(new { message = "مجموع موجودی انبارها با موجودی کاتالوگ همگام نیست." });
        var stock = await db.WarehouseStocks.FirstOrDefaultAsync(x => x.WarehouseId == warehouse.Id && x.ProductId == product.Id, ct);
        if (stock is null)
        {
            if (product.StockQuantity != 0 || request.QuantityChange < 0) return Conflict(new { message = "ابتدا موجودی افتتاحیه محصول را ثبت کنید." });
            stock = new WarehouseStock { WarehouseId = warehouse.Id, ProductId = product.Id, Quantity = 0 }; db.WarehouseStocks.Add(stock);
        }
        var currentLotQuantity = await db.InventoryLots.Where(x => x.WarehouseId == warehouse.Id && x.ProductId == product.Id).SumAsync(x => x.RemainingQuantity, ct);
        if (currentLotQuantity != stock.Quantity) return Conflict(new { message = "لایه‌های بهای تمام‌شده با موجودی انبار همگام نیستند." });
        var reference = string.IsNullOrWhiteSpace(request.Reference) ? Guid.NewGuid().ToString("N") : request.Reference.Trim();
        if (reference.Length > 60) return BadRequest(new { message = "مرجع گردش بیش از حد طولانی است." });
        var idempotency = $"adjust:{warehouse.Id}:{product.Id}:{reference}";
        if (await db.InventoryTransactions.AnyAsync(x => x.IdempotencyKey == idempotency, ct)) return Conflict(new { message = "این گردش قبلاً ثبت شده است." });
        decimal unitCost;
        if (request.QuantityChange > 0)
        {
            if (request.UnitCost <= 0 || request.UnitCost > 100000000000m) return BadRequest(new { message = "برای افزایش موجودی، بهای واحد معتبر الزامی است." });
            unitCost = decimal.Round(request.UnitCost, 2);
            db.InventoryLots.Add(new InventoryLot { WarehouseId = warehouse.Id, ProductId = product.Id, OriginalQuantity = request.QuantityChange, RemainingQuantity = request.QuantityChange, UnitCost = unitCost });
        }
        else
        {
            var quantity = -request.QuantityChange;
            if (stock.Quantity < quantity) return Conflict(new { message = "موجودی انبار برای این اصلاح کافی نیست." });
            var lots = await db.InventoryLots.Where(x => x.WarehouseId == warehouse.Id && x.ProductId == product.Id && x.RemainingQuantity > 0).OrderBy(x => x.ReceivedAtUtc).ThenBy(x => x.Id).ToListAsync(ct);
            if (lots.Sum(x => x.RemainingQuantity) < quantity) return Conflict(new { message = "لایه‌های بهای موجودی برای اصلاح منفی کافی نیستند." });
            var remaining = quantity; decimal value = 0;
            foreach (var lot in lots) { if (remaining == 0) break; var take = Math.Min(remaining, lot.RemainingQuantity); lot.RemainingQuantity -= take; remaining -= take; value += take * lot.UnitCost; }
            unitCost = value / quantity;
        }
        stock.Quantity += request.QuantityChange; stock.UpdatedAtUtc = DateTime.UtcNow;
        product.StockQuantity += request.QuantityChange;
        db.InventoryTransactions.Add(new InventoryTransaction { WarehouseId = warehouse.Id, ProductId = product.Id, Type = request.QuantityChange > 0 ? "AdjustmentIn" : "AdjustmentOut", QuantityDelta = request.QuantityChange, BalanceAfter = stock.Quantity, UnitCost = unitCost, ReferenceType = "Adjustment", ReferenceKey = reference, IdempotencyKey = idempotency });
        db.StockMovements.Add(new StockMovement { ProductId = product.Id, QuantityChange = request.QuantityChange, BalanceAfter = product.StockQuantity, Reason = request.Reason.Trim(), Reference = reference });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { product.Id, product.Name, warehouseId = warehouse.Id, warehouseBalance = stock.Quantity, product.StockQuantity, unitCost });
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory([FromQuery] int? warehouseId, CancellationToken ct) => Ok(await db.WarehouseStocks.AsNoTracking().Include(x => x.Warehouse).Include(x => x.Product)
        .Where(x => !warehouseId.HasValue || x.WarehouseId == warehouseId.Value).OrderBy(x => x.Product!.Name)
        .Select(x => new { x.Id, x.WarehouseId, warehouse = x.Warehouse!.Name, x.ProductId, product = x.Product!.Name, x.Quantity, x.UpdatedAtUtc }).ToListAsync(ct));

    [HttpGet("reorder-alerts")]
    public async Task<IActionResult> ReorderAlerts([FromQuery] int threshold = 5, CancellationToken ct = default)
    {
        threshold = Math.Clamp(threshold, 0, 100000);
        return Ok(await db.WarehouseStocks.AsNoTracking().Include(x => x.Warehouse).Include(x => x.Product).Where(x => x.Quantity <= threshold)
            .OrderBy(x => x.Quantity).Select(x => new { x.WarehouseId, warehouse = x.Warehouse!.Name, x.ProductId, product = x.Product!.Name, x.Quantity, reorderThreshold = threshold }).ToListAsync(ct));
    }

    [HttpGet("valuation")]
    public async Task<IActionResult> Valuation([FromQuery] string method = "FIFO", CancellationToken ct = default)
    {
        if (method is not ("FIFO" or "WeightedAverage")) return BadRequest(new { message = "روش ارزش‌گذاری باید FIFO یا WeightedAverage باشد." });
        var lots = await db.InventoryLots.AsNoTracking().Where(x => x.RemainingQuantity > 0).OrderBy(x => x.ReceivedAtUtc).ToListAsync(ct);
        if (method == "FIFO")
        {
            var layers = lots.Select(x => new { x.ProductId, x.WarehouseId, Quantity = x.RemainingQuantity, UnitCost = x.UnitCost, Value = x.RemainingQuantity * x.UnitCost, x.ReceivedAtUtc }).ToList();
            return Ok(new { method, currency = "TOMAN", totalValue = layers.Sum(x => x.Value), items = layers });
        }
        var rows = lots.GroupBy(x => new { x.ProductId, x.WarehouseId }).Select(g =>
        {
            var quantity = g.Sum(x => x.RemainingQuantity);
            var value = g.Sum(x => x.RemainingQuantity * x.UnitCost);
            var avg = quantity == 0 ? 0 : value / quantity;
            return new { g.Key.ProductId, g.Key.WarehouseId, Quantity = quantity, UnitCost = avg, Value = decimal.Round(avg * quantity, 2) };
        }).ToList();
        return Ok(new { method, currency = "TOMAN", totalValue = rows.Sum(x => x.Value), items = rows });
    }

    [HttpPost("transfers")]
    public async Task<IActionResult> Transfer(TransferRequest request, CancellationToken ct)
    {
        if (request.FromWarehouseId == request.ToWarehouseId || request.Quantity <= 0 || request.Quantity > 1000000 || request.ProductId <= 0) return BadRequest(new { message = "اطلاعات انتقال معتبر نیست." });
        if (!await db.StoreWarehouses.AnyAsync(x => x.Id == request.FromWarehouseId && x.IsActive, ct) || !await db.StoreWarehouses.AnyAsync(x => x.Id == request.ToWarehouseId && x.IsActive, ct)) return BadRequest(new { message = "انبار مبدأ یا مقصد فعال نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var from = await db.WarehouseStocks.FirstOrDefaultAsync(x => x.WarehouseId == request.FromWarehouseId && x.ProductId == request.ProductId, ct);
        if (from is null || from.Quantity < request.Quantity) return Conflict(new { message = "موجودی انبار مبدأ کافی نیست." });
        var to = await db.WarehouseStocks.FirstOrDefaultAsync(x => x.WarehouseId == request.ToWarehouseId && x.ProductId == request.ProductId, ct);
        if (to is null) { to = new WarehouseStock { WarehouseId = request.ToWarehouseId, ProductId = request.ProductId }; db.WarehouseStocks.Add(to); }
        var key = string.IsNullOrWhiteSpace(request.Reference) ? Guid.NewGuid().ToString("N") : request.Reference.Trim();
        if (key.Length > 60) return BadRequest(new { message = "مرجع انتقال نامعتبر است." });
        var idem = $"transfer:{request.FromWarehouseId}:{request.ToWarehouseId}:{request.ProductId}:{key}";
        if (await db.InventoryTransactions.AnyAsync(x => x.IdempotencyKey == idem + ":out", ct)) return Conflict(new { message = "این انتقال قبلاً ثبت شده است." });
        var lots = await db.InventoryLots.Where(x => x.WarehouseId == request.FromWarehouseId && x.ProductId == request.ProductId && x.RemainingQuantity > 0).OrderBy(x => x.ReceivedAtUtc).ToListAsync(ct);
        if (lots.Sum(x => x.RemainingQuantity) != from.Quantity) return Conflict(new { message = "لایه‌های بهای موجودی با موجودی انبار همخوانی ندارند." });
        var destinationLotQuantity = await db.InventoryLots.Where(x => x.WarehouseId == request.ToWarehouseId && x.ProductId == request.ProductId).SumAsync(x => x.RemainingQuantity, ct);
        if (destinationLotQuantity != to.Quantity) return Conflict(new { message = "لایه‌های بهای موجودی انبار مقصد با موجودی آن همخوانی ندارند." });
        var remaining = request.Quantity; decimal transferredValue = 0;
        foreach (var lot in lots) { if (remaining == 0) break; var take = Math.Min(remaining, lot.RemainingQuantity); lot.RemainingQuantity -= take; remaining -= take; transferredValue += take * lot.UnitCost; db.InventoryLots.Add(new InventoryLot { WarehouseId = request.ToWarehouseId, ProductId = request.ProductId, OriginalQuantity = take, RemainingQuantity = take, UnitCost = lot.UnitCost, ReceivedAtUtc = lot.ReceivedAtUtc }); }
        var cost = transferredValue / request.Quantity; from.Quantity -= request.Quantity; to.Quantity += request.Quantity; from.UpdatedAtUtc = to.UpdatedAtUtc = DateTime.UtcNow;
        db.InventoryTransactions.Add(new InventoryTransaction { WarehouseId = from.WarehouseId, ProductId = request.ProductId, Type = "TransferOut", QuantityDelta = -request.Quantity, BalanceAfter = from.Quantity, UnitCost = cost, ReferenceType = "Transfer", ReferenceKey = key, IdempotencyKey = idem + ":out" });
        db.InventoryTransactions.Add(new InventoryTransaction { WarehouseId = to.WarehouseId, ProductId = request.ProductId, Type = "TransferIn", QuantityDelta = request.Quantity, BalanceAfter = to.Quantity, UnitCost = cost, ReferenceType = "Transfer", ReferenceKey = key, IdempotencyKey = idem + ":in" });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { request.ProductId, request.Quantity, fromWarehouseBalance = from.Quantity, toWarehouseBalance = to.Quantity, transferredUnitCost = cost });
    }

    [HttpPost("accounting-posting/sync-purchase-receipts")]
    public async Task<IActionResult> SyncPurchaseReceipts(CancellationToken ct)
    {
        var pending = await db.PurchaseOrders.AsNoTracking().Where(x => x.Status == "Received" && x.ReceivedAtUtc != null && x.ReceivedTotal > 0).OrderBy(x => x.Id).ToListAsync(ct);
        var created = 0; var deferred = 0;
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        foreach (var order in pending)
        {
            if (await db.JournalEntries.AnyAsync(x => x.SourceType == "PurchaseReceipt" && x.SourceReference == order.Number, ct)) continue;
            if (!await db.FiscalPeriods.AnyAsync(x => x.Status == "Open" && x.StartsOn <= order.ReceivedAtUtc!.Value.Date && x.EndsOn >= order.ReceivedAtUtc.Value.Date, ct)) { deferred++; continue; }
            var inventory = await EnsureAccount("1300", "موجودی کالا", "Asset", ct);
            var payable = await EnsureAccount("2100", "حساب‌های پرداختنی تأمین‌کنندگان", "Liability", ct);
            db.JournalEntries.Add(new JournalEntry { EntryNumber = $"AUTO-PO-{order.Id}-{Guid.NewGuid():N}"[..32], EntryDate = order.ReceivedAtUtc!.Value.Date, Description = $"رسید خرید {order.Number}", Status = "Posted", SourceType = "PurchaseReceipt", SourceReference = order.Number, IdempotencyKey = $"purchase-receipt-sync:{order.Id}", CreatedBy = "system:supply-chain-sync", PostedAtUtc = DateTime.UtcNow, Lines = [new JournalLine { AccountId = inventory, Debit = order.ReceivedTotal, Credit = 0, Memo = "افزایش موجودی کالا" }, new JournalLine { AccountId = payable, Debit = 0, Credit = order.ReceivedTotal, Memo = "بدهی به تأمین‌کننده" }] });
            await db.SaveChangesAsync(ct); created++;
        }
        await tx.CommitAsync(ct);
        return Ok(new { createdEntries = created, deferredEvents = deferred, message = "همگام‌سازی اسناد رسید خرید انجام شد." });
    }

    private async Task<int> EnsureAccount(string code, string name, string type, CancellationToken ct)
    {
        var account = await db.ChartOfAccounts.FirstOrDefaultAsync(x => x.Code == code, ct);
        if (account is null) { account = new ChartOfAccount { Code = code, Name = name, AccountType = type }; db.ChartOfAccounts.Add(account); await db.SaveChangesAsync(ct); }
        if (!account.IsActive || account.AccountType != type) throw new InvalidOperationException($"حساب پایه {code} ناسازگار است.");
        return account.Id;
    }
}

public sealed record WarehouseRequest(string Code, string Name, string Address);
public sealed record SupplierRequest(string Name, string? EconomicCode, string? Phone, string? Email, string Address);
public sealed record PurchaseOrderRequest(int SupplierId, int WarehouseId, string Currency, string? Note, List<PurchaseOrderLineRequest> Lines);
public sealed record PurchaseOrderLineRequest(int ProductId, int Quantity, decimal UnitCost);
public sealed record ReceiveRequest(string? ReceiptReference);
public sealed record OpeningBalanceRequest(int WarehouseId, int ProductId, int Quantity, decimal UnitCost);
public sealed record InventoryAdjustmentRequest(int WarehouseId, int ProductId, int QuantityChange, decimal UnitCost, string Reason, string? Reference);
public sealed record TransferRequest(int FromWarehouseId, int ToWarehouseId, int ProductId, int Quantity, string? Reference);
