using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Roles = "Vendor")]
[Route("api/vendors")]
public sealed class VendorFinanceController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("finance/summary")]
    public async Task<IActionResult> FinanceSummary(CancellationToken ct)
    {
        var vendor = await GetVendor(ct); if (vendor is null) return Forbid();
        var balance = await db.VendorLedgerEntries.Where(x => x.VendorId == vendor.Id).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var pending = await db.VendorPayoutRequests.Where(x => x.VendorId == vendor.Id && (x.Status == "Pending" || x.Status == "Approved"))
            .SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        return Ok(new { ledgerBalance = balance, pendingPayouts = pending, availableBalance = balance, currency = "TOMAN", note = "موجودی بر اساس دفتر ثبت‌شده است؛ پرداخت بانکی فقط پس از ثبت مرجع تسویه توسط مدیر انجام‌شده تلقی می‌شود." });
    }

    [HttpGet("finance/ledger")]
    public async Task<IActionResult> Ledger(CancellationToken ct)
    {
        var vendor = await GetVendor(ct); if (vendor is null) return Forbid();
        return Ok(await db.VendorLedgerEntries.AsNoTracking().Where(x => x.VendorId == vendor.Id)
            .OrderByDescending(x => x.CreatedAtUtc).Take(300)
            .Select(x => new { x.Id, x.Type, x.Amount, x.ReferenceType, x.ReferenceKey, x.Description, x.CreatedAtUtc }).ToListAsync(ct));
    }

    [HttpGet("finance/payouts")]
    public async Task<IActionResult> Payouts(CancellationToken ct)
    {
        var vendor = await GetVendor(ct); if (vendor is null) return Forbid();
        return Ok(await db.VendorPayoutRequests.AsNoTracking().Where(x => x.VendorId == vendor.Id)
            .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Id, x.Amount, x.Status, x.AdminNote, x.PaymentReference, x.CreatedAtUtc, x.ReviewedAtUtc, x.PaidAtUtc }).ToListAsync(ct));
    }

    [HttpPost("finance/payouts")]
    public async Task<IActionResult> RequestPayout(PayoutRequest request, CancellationToken ct)
    {
        var vendor = await GetVendor(ct); if (vendor is null) return Forbid();
        if (request.Amount < 50000m || request.Amount > 1_000_000_000m) return BadRequest(new { message = "مبلغ برداشت باید حداقل ۵۰٬۰۰۰ و حداکثر یک میلیارد تومان باشد." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var balance = await db.VendorLedgerEntries.Where(x => x.VendorId == vendor.Id).SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        if (balance < request.Amount) return Conflict(new { message = "موجودی قابل برداشت کافی نیست." });
        var payout = new VendorPayoutRequest { VendorId = vendor.Id, Amount = request.Amount, Status = "Pending" };
        db.VendorPayoutRequests.Add(payout);
        await db.SaveChangesAsync(ct);
        db.VendorLedgerEntries.Add(new VendorLedgerEntry { VendorId = vendor.Id, Type = "PayoutHold", Amount = -request.Amount,
            ReferenceType = "Payout", ReferenceKey = payout.Id.ToString(), Description = $"رزرو موجودی برای درخواست برداشت شماره {payout.Id}" });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return CreatedAtAction(nameof(Payouts), new { id = payout.Id, payout.Amount, payout.Status });
    }

    [HttpGet("warehouses")]
    public async Task<IActionResult> Warehouses(CancellationToken ct)
    {
        var vendor = await GetVendor(ct); if (vendor is null) return Forbid();
        var warehouses = await db.VendorWarehouses.Where(x => x.VendorId == vendor.Id).OrderBy(x => x.Id).ToListAsync(ct);
        if (warehouses.Count == 0)
        {
            var main = new VendorWarehouse { VendorId = vendor.Id, Name = "انبار اصلی", Address = "" };
            db.VendorWarehouses.Add(main); await db.SaveChangesAsync(ct);
            var products = await db.Products.Where(x => x.VendorId == vendor.Id).ToListAsync(ct);
            foreach (var product in products) db.VendorInventories.Add(new VendorInventory { VendorId = vendor.Id, WarehouseId = main.Id, ProductId = product.Id, Quantity = product.StockQuantity });
            await db.SaveChangesAsync(ct); warehouses.Add(main);
        }
        return Ok(warehouses.Select(x => new { x.Id, x.Name, x.Address, x.IsActive, x.CreatedAtUtc }));
    }

    [HttpPost("warehouses")]
    public async Task<IActionResult> CreateWarehouse(WarehouseRequest request, CancellationToken ct)
    {
        var vendor = await GetVendor(ct); if (vendor is null) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100 || (request.Address?.Length ?? 0) > 500)
            return BadRequest(new { message = "نام و نشانی انبار معتبر نیست." });
        var name = request.Name.Trim();
        if (await db.VendorWarehouses.AnyAsync(x => x.VendorId == vendor.Id && x.Name == name, ct))
            return Conflict(new { message = "انبار دیگری با این نام وجود دارد." });
        var warehouse = new VendorWarehouse { VendorId = vendor.Id, Name = name, Address = request.Address?.Trim() ?? "" };
        db.VendorWarehouses.Add(warehouse); await db.SaveChangesAsync(ct);
        return Ok(new { warehouse.Id, warehouse.Name, warehouse.Address, warehouse.IsActive });
    }

    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory(CancellationToken ct)
    {
        var vendor = await GetVendor(ct); if (vendor is null) return Forbid();
        var rows = await db.VendorInventories.AsNoTracking().Where(x => x.VendorId == vendor.Id)
            .Select(x => new { x.Id, x.ProductId, ProductName = x.Product!.Name, x.WarehouseId, WarehouseName = x.Warehouse!.Name, x.Quantity, x.UpdatedAtUtc }).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPut("inventory/{productId:int}")]
    public async Task<IActionResult> SetInventory(int productId, InventoryUpdateRequest request, CancellationToken ct)
    {
        var vendor = await GetVendor(ct); if (vendor is null) return Forbid();
        if (request.Quantity is < 0 or > 1_000_000) return BadRequest(new { message = "موجودی باید بین صفر تا یک میلیون باشد." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var product = await db.Products.FirstOrDefaultAsync(x => x.Id == productId && x.VendorId == vendor.Id, ct);
        if (product is null) return NotFound();
        var warehouse = await db.VendorWarehouses.FirstOrDefaultAsync(x => x.Id == request.WarehouseId && x.VendorId == vendor.Id && x.IsActive, ct);
        if (warehouse is null) return BadRequest(new { message = "انبار معتبر نیست." });
        var row = await db.VendorInventories.FirstOrDefaultAsync(x => x.ProductId == productId && x.WarehouseId == warehouse.Id, ct);
        var old = row?.Quantity ?? 0;
        if (row is null) { row = new VendorInventory { VendorId = vendor.Id, WarehouseId = warehouse.Id, ProductId = productId }; db.VendorInventories.Add(row); }
        row.Quantity = request.Quantity; row.UpdatedAtUtc = DateTime.UtcNow;
        var total = await db.VendorInventories.Where(x => x.ProductId == productId && x.VendorId == vendor.Id && x.WarehouseId != warehouse.Id).SumAsync(x => (int?)x.Quantity, ct) ?? 0;
        product.StockQuantity = total + request.Quantity;
        if (request.Quantity != old) db.StockMovements.Add(new StockMovement { ProductId = product.Id, QuantityChange = request.Quantity - old,
            BalanceAfter = product.StockQuantity, Reason = "اصلاح موجودی انبار فروشنده", Reference = $"VENDOR-WH-{warehouse.Id}" });
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { productId, warehouseId = warehouse.Id, quantity = request.Quantity, totalStock = product.StockQuantity });
    }

    private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private Task<Vendor?> GetVendor(CancellationToken ct) => db.Vendors.FirstOrDefaultAsync(x => x.CustomerId == CustomerId && x.Status == "Approved", ct);
}

public sealed record PayoutRequest(decimal Amount);
public sealed record WarehouseRequest(string Name, string? Address);
public sealed record InventoryUpdateRequest(int WarehouseId, int Quantity);
