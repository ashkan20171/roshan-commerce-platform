using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/admin/business")]
public sealed class AdminBusinessController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("crm/summary")]
    public async Task<IActionResult> CrmSummary(CancellationToken ct)
    {
        var customers = await db.Customers.AsNoTracking().Select(c => new
        {
            c.Id, c.FullName, c.Email, c.CreatedAtUtc,
            OrderCount = c.Orders.Count,
            LifetimeValue = c.Orders.Where(o => o.Status is "Paid" or "Processing" or "Shipped" or "Delivered").Sum(o => (decimal?)o.Total) ?? 0m,
            LastOrderAtUtc = c.Orders.OrderByDescending(o => o.CreatedAtUtc).Select(o => (DateTime?)o.CreatedAtUtc).FirstOrDefault(),
        }).OrderByDescending(x => x.LifetimeValue).Take(500).ToListAsync(ct);
        var ids = customers.Select(x => x.Id).ToArray();
        var balances = await db.LoyaltyTransactions.AsNoTracking().Where(x => ids.Contains(x.CustomerId))
            .GroupBy(x => x.CustomerId).Select(g => new { CustomerId = g.Key, Points = g.Sum(x => x.PointsDelta) }).ToDictionaryAsync(x => x.CustomerId, x => x.Points, ct);
        return Ok(customers.Select(x => new { x.Id, x.FullName, x.Email, x.CreatedAtUtc, x.OrderCount, x.LifetimeValue, x.LastOrderAtUtc, LoyaltyPoints = balances.GetValueOrDefault(x.Id) }));
    }

    [HttpGet("loyalty/transactions")]
    public async Task<IActionResult> LoyaltyTransactions(CancellationToken ct) => Ok(await db.LoyaltyTransactions.AsNoTracking()
        .Include(x => x.Customer).OrderByDescending(x => x.CreatedAtUtc).Take(500)
        .Select(x => new { x.Id, x.CustomerId, CustomerName = x.Customer!.FullName, CustomerEmail = x.Customer.Email, x.OrderId, x.PointsDelta, x.Type, x.Description, x.CreatedAtUtc }).ToListAsync(ct));

    [HttpPost("loyalty/adjustments")]
    public async Task<IActionResult> AdjustLoyalty(LoyaltyAdjustmentRequest request, CancellationToken ct)
    {
        if (request.PointsDelta == 0 || Math.Abs((long)request.PointsDelta) > 100000 || string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 240)
            return BadRequest(new { message = "مقدار امتیاز و توضیحات معتبر الزامی است." });
        var customer = await db.Customers.FirstOrDefaultAsync(x => x.Id == request.CustomerId, ct);
        if (customer is null) return NotFound(new { message = "مشتری پیدا نشد." });
        var balance = await db.LoyaltyTransactions.Where(x => x.CustomerId == customer.Id).SumAsync(x => x.PointsDelta, ct);
        if (balance + request.PointsDelta < 0) return Conflict(new { message = "مانده امتیاز مشتری برای این کسر کافی نیست." });
        db.LoyaltyTransactions.Add(new LoyaltyTransaction { CustomerId = customer.Id, PointsDelta = request.PointsDelta, Type = "Adjustment", Description = request.Description.Trim() });
        await db.SaveChangesAsync(ct);
        return Ok(new { balance = balance + request.PointsDelta });
    }

    [HttpPost("loyalty/award-delivered/{orderId:int}")]
    public async Task<IActionResult> AwardDeliveredOrder(int orderId, CancellationToken ct)
    {
        var order = await db.Orders.FirstOrDefaultAsync(x => x.Id == orderId, ct);
        if (order is null) return NotFound();
        if (order.Status != "Delivered") return Conflict(new { message = "امتیاز فقط برای سفارش تحویل‌شده تعلق می‌گیرد." });
        if (await db.LoyaltyTransactions.AnyAsync(x => x.OrderId == orderId && x.Type == "OrderReward", ct))
            return Conflict(new { message = "امتیاز این سفارش قبلاً ثبت شده است." });
        var points = (int)Math.Floor(order.Total / 100000m);
        if (points <= 0) return BadRequest(new { message = "مبلغ سفارش برای دریافت امتیاز کافی نیست." });
        db.LoyaltyTransactions.Add(new LoyaltyTransaction { CustomerId = order.CustomerId, OrderId = order.Id, PointsDelta = points, Type = "OrderReward", Description = $"امتیاز سفارش {order.OrderNumber}" });
        await db.SaveChangesAsync(ct);
        return Ok(new { orderId, points });
    }

    [HttpGet("finance/entries")]
    public async Task<IActionResult> FinanceEntries(CancellationToken ct) => Ok(await db.FinanceEntries.AsNoTracking()
        .OrderByDescending(x => x.CreatedAtUtc).Take(500).ToListAsync(ct));

    [HttpGet("finance/summary")]
    public async Task<IActionResult> FinanceSummary(CancellationToken ct)
    {
        var entries = db.FinanceEntries.AsNoTracking();
        var income = await entries.Where(x => x.EntryType == "Income").SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var expense = await entries.Where(x => x.EntryType == "Expense").SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        var paidSales = await db.Orders.AsNoTracking().Where(x => x.Status is "Paid" or "Processing" or "Shipped" or "Delivered").SumAsync(x => (decimal?)x.Total, ct) ?? 0m;
        return Ok(new { manualIncome = income, manualExpense = expense, netManual = income - expense, recognizedOrderSales = paidSales, note = "فروش سفارش‌ها جدا از درآمد/هزینه دستی نمایش داده شده تا دوباره‌شماری رخ ندهد؛ این گزارش جایگزین صورت‌های مالی حسابداری نیست." });
    }

    [HttpPost("finance/entries")]
    public async Task<IActionResult> AddFinanceEntry(FinanceEntryRequest request, CancellationToken ct)
    {
        if (request.EntryType is not ("Income" or "Expense") || request.Amount <= 0 || request.Amount > 1_000_000_000_000m || string.IsNullOrWhiteSpace(request.Category) || string.IsNullOrWhiteSpace(request.Description) || request.Category.Trim().Length > 60 || request.Description.Trim().Length > 240)
            return BadRequest(new { message = "نوع، مبلغ، دسته‌بندی و شرح معتبر الزامی است." });
        var entry = new FinanceEntry { EntryType = request.EntryType, Amount = request.Amount, Category = request.Category.Trim(), Description = request.Description.Trim(), Reference = string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim(), CreatedBy = User.FindFirstValue(ClaimTypes.Email) ?? "admin" };
        db.FinanceEntries.Add(entry); await db.SaveChangesAsync(ct); return Ok(new { entry.Id });
    }
}

public sealed record LoyaltyAdjustmentRequest(int CustomerId, int PointsDelta, string Description);
public sealed record FinanceEntryRequest(string EntryType, string Category, string Description, decimal Amount, string? Reference);
