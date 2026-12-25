using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize, Route("api/customer-experience/cart-snapshot")]
public sealed class CustomerCartController(RoshanDbContext db) : ControllerBase
{
    private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    [HttpPut]
    public async Task<IActionResult> Upsert(CartSnapshotRequest request, CancellationToken ct)
    {
        if (request.Items is null || request.Items.Count > 50 || request.Items.Any(x => x.ProductId <= 0 || x.Quantity is < 1 or > 20)) return BadRequest(new { message = "اقلام سبد خرید معتبر نیستند." });
        var ids = request.Items.Select(x => x.ProductId).Distinct().ToArray();
        var products = await db.Products.AsNoTracking().Where(x => ids.Contains(x.Id) && x.IsActive).Select(x => new { x.Id, x.Price, x.Name }).ToListAsync(ct);
        if (products.Count != ids.Length) return BadRequest(new { message = "یکی از محصولات سبد دیگر در دسترس نیست." });
        var total = request.Items.Sum(i => products.Single(p => p.Id == i.ProductId).Price * i.Quantity);
        var json = JsonSerializer.Serialize(request.Items);
        var cart = await db.AbandonedCarts.SingleOrDefaultAsync(x => x.CustomerId == CustomerId, ct);
        if (request.Items.Count == 0)
        {
            if (cart is not null) { cart.Status = "Cleared"; cart.ItemCount = 0; cart.ItemsJson = "[]"; cart.LastActivityAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(ct); }
            return NoContent();
        }
        if (cart is null) { cart = new AbandonedCart { CustomerId = CustomerId }; db.AbandonedCarts.Add(cart); }
        cart.ItemsJson = json; cart.ItemCount = request.Items.Sum(x => x.Quantity); cart.EstimatedTotal = total; cart.Currency = "TOMAN"; cart.Status = "Open"; cart.LastActivityAtUtc = DateTime.UtcNow; cart.ReminderQueuedAtUtc = null;
        await db.SaveChangesAsync(ct); return Ok(new { cart.Id, cart.ItemCount, cart.EstimatedTotal, cart.LastActivityAtUtc });
    }
}

public sealed record CartSnapshotItem(int ProductId, int Quantity);
public sealed record CartSnapshotRequest(List<CartSnapshotItem> Items);
