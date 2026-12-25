using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/crm")]
public sealed class AdminCrmController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var customers = await db.Customers.AsNoTracking().Select(c => new
        {
            c.Id, c.FullName, c.Email, c.CreatedAtUtc,
            LastOrder = db.Orders.Where(o => o.CustomerId == c.Id && o.Status == "Delivered").Max(o => (DateTime?)o.DeliveredAtUtc),
            Frequency = db.Orders.Count(o => o.CustomerId == c.Id && o.Status == "Delivered" && o.DeliveredAtUtc >= now.AddDays(-365)),
            Monetary = db.Orders.Where(o => o.CustomerId == c.Id && o.Status == "Delivered" && o.DeliveredAtUtc >= now.AddDays(-365)).Sum(o => (decimal?)o.Total) ?? 0m
        }).OrderByDescending(x => x.Monetary).Take(2000).ToListAsync(ct);
        var rows = customers.Select(c => {
            var recency = c.LastOrder.HasValue ? (int?)Math.Max(0, (now - c.LastOrder.Value).TotalDays) : null;
            var segment = c.Frequency >= 5 && recency <= 60 && c.Monetary >= 5_000_000m ? "Champions" : c.Frequency >= 2 && recency <= 120 ? "Loyal" : c.Frequency == 1 ? "New" : recency > 180 ? "AtRisk" : "NeedAttention";
            return new { c.Id, c.FullName, c.Email, c.CreatedAtUtc, lastOrderAtUtc = c.LastOrder, recencyDays = recency, frequency = c.Frequency, monetaryToman = c.Monetary, segment };
        }).ToList();
        return Ok(new { totalCustomers = rows.Count, champions = rows.Count(x => x.segment == "Champions"), loyal = rows.Count(x => x.segment == "Loyal"), atRisk = rows.Count(x => x.segment == "AtRisk"), newCustomers = rows.Count(x => x.segment == "New"), customers = rows });
    }

    [HttpGet("customers/{customerId:int}/notes")]
    public async Task<IActionResult> Notes(int customerId, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, ct)) return NotFound();
        return Ok(await db.CustomerCrmNotes.AsNoTracking().Where(x => x.CustomerId == customerId).OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.Category, x.Body, x.CreatedBy, x.CreatedAtUtc }).Take(100).ToListAsync(ct));
    }

    [HttpPost("customers/{customerId:int}/notes")]
    public async Task<IActionResult> AddNote(int customerId, CrmNoteRequest request, CancellationToken ct)
    {
        var body = request.Body?.Trim() ?? "";
        if (body.Length is < 3 or > 2000) return BadRequest(new { message = "یادداشت باید بین ۳ تا ۲۰۰۰ نویسه باشد." });
        if (!await db.Customers.AnyAsync(x => x.Id == customerId, ct)) return NotFound();
        var note = new CustomerCrmNote { CustomerId = customerId, Category = string.IsNullOrWhiteSpace(request.Category) ? "General" : request.Category.Trim()[..Math.Min(32, request.Category.Trim().Length)], Body = body, CreatedBy = User.FindFirstValue(ClaimTypes.Email) ?? "Admin" };
        db.CustomerCrmNotes.Add(note); await db.SaveChangesAsync(ct);
        return Ok(new { note.Id, note.CreatedAtUtc });
    }

    [HttpGet("abandoned-carts")]
    public async Task<IActionResult> AbandonedCarts(CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow.AddHours(-1);
        var rows = await db.AbandonedCarts.AsNoTracking().Include(x => x.Customer)
            .Where(x => x.Status == "Open" && x.ItemCount > 0 && x.LastActivityAtUtc <= cutoff && !db.Orders.Any(o => o.CustomerId == x.CustomerId && o.CreatedAtUtc >= x.LastActivityAtUtc && o.Status != "Cancelled"))
            .OrderBy(x => x.LastActivityAtUtc).Take(500)
            .Select(x => new { x.Id, x.CustomerId, customerName = x.Customer!.FullName, email = x.Customer.Email, x.ItemCount, x.EstimatedTotal, x.Currency, x.LastActivityAtUtc, x.ReminderQueuedAtUtc, optedIn = db.NewsletterSubscribers.Any(n => n.Email == x.Customer.Email.ToLower() && n.IsActive) })
            .ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost("abandoned-carts/{id:long}/queue-reminder")]
    public async Task<IActionResult> QueueReminder(long id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var cart = await db.AbandonedCarts.Include(x => x.Customer).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (cart is null || cart.Status != "Open" || cart.ItemCount == 0) return NotFound();
        var email = cart.Customer!.Email.Trim().ToLowerInvariant();
        var consent = await db.NewsletterSubscribers.AnyAsync(x => x.Email == email && x.IsActive, ct);
        if (!consent) return Conflict(new { message = "برای این مشتری رضایت فعال دریافت پیام بازاریابی ثبت نشده است." });
        var key = $"abandoned-cart:{cart.Id}:reminder:v1";
        if (await db.MarketingMessageOutbox.AnyAsync(x => x.IdempotencyKey == key, ct)) return Conflict(new { message = "یادآور این سبد قبلاً در صف ثبت شده است." });
        db.MarketingMessageOutbox.Add(new MarketingMessageOutbox { CustomerId = cart.CustomerId, Destination = email, IdempotencyKey = key, PayloadJson = JsonSerializer.Serialize(new { cartId = cart.Id, customerName = cart.Customer.FullName, cart.EstimatedTotal, cart.Currency, itemCount = cart.ItemCount }), Status = "PendingProvider" });
        cart.ReminderQueuedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return Ok(new { message = "یادآور در صف خروجی ثبت شد؛ ارسال واقعی نیازمند اتصال ارائه‌دهنده ایمیل است." });
    }

    [HttpGet("message-outbox")]
    public async Task<IActionResult> Outbox(CancellationToken ct) => Ok(await db.MarketingMessageOutbox.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(200)
        .Select(x => new { x.Id, x.Channel, x.Template, x.Destination, x.Status, x.CreatedAtUtc }).ToListAsync(ct));
}

public sealed record CrmNoteRequest(string Body, string? Category);
