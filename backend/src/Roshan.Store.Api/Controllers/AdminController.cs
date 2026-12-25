using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/admin")]
public sealed class AdminController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var today = DateTime.UtcNow.Date;
        var orders = db.Orders.AsNoTracking();
        return Ok(new
        {
            Products = await db.Products.CountAsync(ct),
            ActiveProducts = await db.Products.CountAsync(x => x.IsActive, ct),
            Customers = await db.Customers.CountAsync(ct),
            Orders = await orders.CountAsync(ct),
            TodayOrders = await orders.CountAsync(x => x.CreatedAtUtc >= today, ct),
            Revenue = await orders.Where(x => x.Status == "Paid" || x.Status == "Processing" || x.Status == "Shipped" || x.Status == "Delivered").SumAsync(x => (decimal?)x.Total, ct) ?? 0m
        });
    }
}
