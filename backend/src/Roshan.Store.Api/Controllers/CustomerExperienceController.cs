using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize, Route("api/customer-experience")]
public sealed class CustomerExperienceController(RoshanDbContext db) : ControllerBase
{
    private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("wallet")]
    public async Task<IActionResult> Wallet(CancellationToken ct)
    {
        var balance = await db.WalletTransactions.Where(x => x.CustomerId == CustomerId)
            .SumAsync(x => (long?)x.AmountDelta, ct) ?? 0;
        var rows = await db.WalletTransactions.AsNoTracking().Where(x => x.CustomerId == CustomerId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(100)
            .Select(x => new { x.AmountDelta, x.Type, x.Description, x.CreatedAtUtc }).ToListAsync(ct);
        return Ok(new { balance, transactions = rows });
    }

    [HttpPost("wallet/redeem-points")]
    public async Task<IActionResult> RedeemPoints(RedeemPointsRequest request, CancellationToken ct)
    {
        if (request.Points < 100 || request.Points % 100 != 0 || request.Points > 10000)
            return BadRequest(new { message = "تبدیل امتیاز باید مضربی از ۱۰۰ و حداکثر ۱۰۰۰۰ امتیاز باشد." });
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var points = await db.LoyaltyTransactions.Where(x => x.CustomerId == CustomerId).SumAsync(x => (int?)x.PointsDelta, ct) ?? 0;
        if (points < request.Points) return Conflict(new { message = "امتیاز کافی برای تبدیل وجود ندارد." });
        var reference = $"POINTS-{Guid.NewGuid():N}";
        db.LoyaltyTransactions.Add(new LoyaltyTransaction { CustomerId = CustomerId, PointsDelta = -request.Points, Type = "Redeemed", Description = "تبدیل امتیاز به کیف پول" });
        var credit = (long)request.Points * 100; // هر امتیاز = ۱۰۰ واحد پولی (ریال)
        db.WalletTransactions.Add(new WalletTransaction { CustomerId = CustomerId, AmountDelta = credit, Type = "PointsConversion", Description = $"تبدیل {request.Points} امتیاز به اعتبار کیف پول", Reference = reference });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(new { pointsSpent = request.Points, walletCredit = credit, message = "امتیازها با موفقیت به اعتبار کیف پول تبدیل شدند." });
    }

    [HttpGet("tier")]
    public async Task<IActionResult> Tier(CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddDays(-365);
        var spend = await db.Orders.Where(x => x.CustomerId == CustomerId && x.Status == "Delivered" && x.DeliveredAtUtc >= since)
            .SumAsync(x => (decimal?)x.Total, ct) ?? 0;
        var tier = spend >= 100_000_000m ? "VIP" : spend >= 50_000_000m ? "Gold" : spend >= 15_000_000m ? "Silver" : "Bronze";
        var next = tier switch { "Bronze" => 15_000_000m, "Silver" => 50_000_000m, "Gold" => 100_000_000m, _ => 100_000_000m };
        return Ok(new { tier, annualSpend = spend, nextTierThreshold = tier == "VIP" ? (decimal?)null : next, progressPercent = tier == "VIP" ? 100 : Math.Min(100, (double)(spend / next * 100)) });
    }

    [HttpGet("referral")]
    public async Task<IActionResult> Referral(CancellationToken ct)
    {
        var owner = await db.Customers.SingleAsync(x => x.Id == CustomerId, ct);
        if (string.IsNullOrWhiteSpace(owner.ReferralCode))
        {
            owner.ReferralCode = "ROSHAN" + Convert.ToHexString(RandomNumberGenerator.GetBytes(6));
            await db.SaveChangesAsync(ct);
        }
        var code = owner.ReferralCode;
        var referrals = await db.CustomerReferrals.AsNoTracking().Where(x => x.ReferrerCustomerId == CustomerId)
            .OrderByDescending(x => x.CreatedAtUtc).Select(x => new { x.Status, x.CreatedAtUtc, ReferredEmail = x.Referred!.Email }).ToListAsync(ct);
        return Ok(new { code, referrals, note = "پاداش دعوت پس از احراز اولین سفارش تحویل‌شده محاسبه می‌شود." });
    }

    [HttpPost("referral/claim")]
    public async Task<IActionResult> ClaimReferral(ClaimReferralRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (code.Length != 18 || !code.StartsWith("ROSHAN", StringComparison.Ordinal)) return BadRequest(new { message = "کد دعوت معتبر نیست." });
        var referrer = await db.Customers.SingleOrDefaultAsync(x => x.ReferralCode == code, ct);
        if (referrer is null) return NotFound(new { message = "صاحب کد دعوت پیدا نشد." });
        var referrerId = referrer.Id;
        if (referrerId == CustomerId) return BadRequest(new { message = "امکان استفاده از کد دعوت خودتان وجود ندارد." });
        if (await db.CustomerReferrals.AnyAsync(x => x.ReferredCustomerId == CustomerId, ct)) return Conflict(new { message = "برای این حساب قبلاً کد دعوت ثبت شده است." });
        db.CustomerReferrals.Add(new CustomerReferral { ReferrerCustomerId = referrerId, ReferredCustomerId = CustomerId, Code = code });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "کد دعوت ثبت شد؛ پس از تکمیل اولین سفارش واجد شرایط، پاداش بررسی می‌شود." });
    }

    [HttpGet("tickets")]
    public async Task<IActionResult> Tickets(CancellationToken ct)
    {
        var items = await db.SupportTickets.AsNoTracking().Where(x => x.CustomerId == CustomerId)
            .OrderByDescending(x => x.UpdatedAtUtc).Select(x => new { x.Id, x.Subject, x.Category, x.Priority, x.Status, x.CreatedAtUtc, x.UpdatedAtUtc,
                messages = x.Messages.OrderBy(m => m.CreatedAtUtc).Select(m => new { m.Id, m.SenderRole, m.Body, m.CreatedAtUtc }) }).ToListAsync(ct);
        return Ok(items);
    }

    [HttpPost("tickets")]
    public async Task<IActionResult> CreateTicket(CreateTicketRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Trim().Length > 140 || string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > 3000)
            return BadRequest(new { message = "عنوان و متن پیام الزامی است و باید در محدوده مجاز باشد." });
        var ticket = new SupportTicket { CustomerId = CustomerId, Subject = request.Subject.Trim(), Category = request.Category is "Order" or "Payment" or "Product" or "Other" ? request.Category : "General" };
        ticket.Messages.Add(new SupportMessage { SenderCustomerId = CustomerId, SenderRole = "Customer", Body = request.Message.Trim() });
        db.SupportTickets.Add(ticket);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Tickets), new { id = ticket.Id }, new { ticket.Id, ticket.Subject, ticket.Status });
    }

    [HttpPost("tickets/{id:long}/messages")]
    public async Task<IActionResult> Reply(long id, TicketMessageRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > 3000) return BadRequest(new { message = "متن پیام الزامی است." });
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == CustomerId, ct);
        if (ticket is null) return NotFound();
        if (ticket.Status == "Closed") return Conflict(new { message = "این تیکت بسته شده است." });
        db.SupportMessages.Add(new SupportMessage { TicketId = id, SenderCustomerId = CustomerId, SenderRole = "Customer", Body = request.Message.Trim() });
        ticket.Status = "Open"; ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "پاسخ شما ثبت شد." });
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken ct)
    {
        var unreadCount = await db.CustomerNotifications.CountAsync(x => x.CustomerId == CustomerId && !x.IsRead, ct);
        var items = await db.CustomerNotifications.AsNoTracking().Where(x => x.CustomerId == CustomerId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(50)
            .Select(x => new { x.Id, x.Title, x.Body, x.Type, x.Link, x.IsRead, x.CreatedAtUtc }).ToListAsync(ct);
        return Ok(new { unreadCount, items });
    }

    [HttpPost("notifications/{id:long}/read")]
    public async Task<IActionResult> MarkRead(long id, CancellationToken ct)
    {
        var item = await db.CustomerNotifications.SingleOrDefaultAsync(x => x.Id == id && x.CustomerId == CustomerId, ct);
        if (item is null) return NotFound();
        item.IsRead = true; await db.SaveChangesAsync(ct); return NoContent();
    }
}

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/support")]
public sealed class AdminSupportController(RoshanDbContext db, IHubContext<StoreRealtimeHub> hub) : ControllerBase
{
    [HttpGet("tickets")]
    public async Task<IActionResult> Tickets([FromQuery] string? status, CancellationToken ct)
    {
        var query = db.SupportTickets.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);
        var result = await query.OrderByDescending(x => x.UpdatedAtUtc).Take(200)
            .Select(x => new { x.Id, x.Subject, x.Category, x.Priority, x.Status, x.CreatedAtUtc, x.UpdatedAtUtc, CustomerName = x.Customer!.FullName, CustomerEmail = x.Customer.Email,
                messages = x.Messages.OrderBy(m => m.CreatedAtUtc).Select(m => new { m.Id, m.SenderRole, m.Body, m.CreatedAtUtc }) }).ToListAsync(ct);
        return Ok(result);
    }

    [HttpPost("tickets/{id:long}/messages")]
    public async Task<IActionResult> Reply(long id, TicketMessageRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Trim().Length > 3000) return BadRequest();
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (ticket is null) return NotFound();
        db.SupportMessages.Add(new SupportMessage { TicketId = id, SenderCustomerId = null, SenderRole = "Admin", Body = request.Message.Trim() });
        db.CustomerNotifications.Add(new CustomerNotification { CustomerId = ticket.CustomerId, Title = "پاسخ جدید پشتیبانی", Body = $"برای تیکت «{ticket.Subject}» پاسخ جدیدی ثبت شد.", Type = "Support", Link = "/support" });
        ticket.Status = "WaitingForCustomer"; ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await hub.Clients.Group($"customer:{ticket.CustomerId}").SendAsync("customer.notification", new { title = "پاسخ جدید پشتیبانی", body = $"برای تیکت «{ticket.Subject}» پاسخ جدیدی ثبت شد.", type = "Support", link = "/support" }, ct);
        return Ok(new { message = "پاسخ پشتیبانی ارسال شد." });
    }

    [HttpPatch("tickets/{id:long}/status")]
    public async Task<IActionResult> SetStatus(long id, TicketStatusRequest request, CancellationToken ct)
    {
        if (request.Status is not ("Open" or "WaitingForCustomer" or "InProgress" or "Closed")) return BadRequest();
        var ticket = await db.SupportTickets.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (ticket is null) return NotFound();
        ticket.Status = request.Status; ticket.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct); return NoContent();
    }
}

public sealed record RedeemPointsRequest(int Points);
public sealed record ClaimReferralRequest(string Code);
public sealed record CreateTicketRequest(string Subject, string Message, string? Category);
public sealed record TicketMessageRequest(string Message);
public sealed record TicketStatusRequest(string Status);
