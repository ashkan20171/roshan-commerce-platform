using Microsoft.AspNetCore.RateLimiting;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Route("api/engagement")]
public sealed class EngagementController(RoshanDbContext db) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("newsletter/subscribe")]
    public async Task<IActionResult> Subscribe(NewsletterRequest request, CancellationToken ct)
    {
        var email = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || email.Length > 254 || !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            return BadRequest(new { message = "نشانی ایمیل معتبر نیست." });
        if (!request.Consent) return BadRequest(new { message = "برای عضویت، تأیید دریافت خبرنامه الزامی است." });

        var existing = await db.NewsletterSubscribers.SingleOrDefaultAsync(x => x.Email == email, ct);
        if (existing is not null)
        {
            if (existing.IsActive) return Ok(new { message = "این ایمیل از قبل عضو خبرنامه روشن است." });
            existing.IsActive = true;
            existing.ConsentedAtUtc = DateTime.UtcNow;
            existing.UnsubscribedAtUtc = null;
            await db.SaveChangesAsync(ct);
            return Ok(new { message = "عضویت خبرنامه دوباره فعال شد." });
        }

        db.NewsletterSubscribers.Add(new NewsletterSubscriber { Email = email, ConsentSource = "WebsiteFooter" });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "عضویت شما در خبرنامه روشن ثبت شد." });
    }
}

public sealed record NewsletterRequest(string Email, bool Consent);

[ApiController]
[Route("api/assistant")]
public sealed class ShoppingAssistantController(RoshanDbContext db, ShoppingAssistantService assistant) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("recommend")]
    [EnableRateLimiting("assistant")]
    public async Task<IActionResult> Recommend(AssistantRequest request, CancellationToken ct)
    {
        var prompt = Normalize(request.Message ?? "");
        if (prompt.Length < 3 || prompt.Length > 500)
            return BadRequest(new { message = "پیام باید بین ۳ تا ۵۰۰ نویسه باشد." });

        var products = await db.Products.AsNoTracking().Include(x => x.Category)
            .Where(x => x.IsActive && x.StockQuantity > 0)
            .OrderByDescending(x => x.IsFeatured).ThenByDescending(x => x.CreatedAtUtc)
            .Take(400).ToListAsync(ct);

        var terms = Expand(prompt).Distinct().Take(12).ToArray();
        var budget = ParseBudget(prompt);
        var ranked = products.Select(p => new
        {
            Product = p,
            Score = terms.Sum(term =>
                (Normalize(p.Name).Contains(term) ? 5 : 0) +
                (Normalize(p.Description).Contains(term) ? 2 : 0) +
                (Normalize(p.Category?.Name ?? "").Contains(term) ? 4 : 0) +
                (Normalize(p.Tone).Contains(term) ? 1 : 0)) +
                (budget.HasValue && p.Price <= budget.Value ? 2 : 0)
        })
        .Where(x => x.Score > 0 || budget.HasValue)
        .OrderByDescending(x => x.Score)
        .ThenBy(x => budget.HasValue ? x.Product.Price : decimal.MaxValue)
        .Take(5)
        .Select(x => new { id = x.Product.Id, name = x.Product.Name, slug = x.Product.Slug, description = x.Product.Description, price = x.Product.Price, compareAtPrice = x.Product.CompareAtPrice, tone = x.Product.Tone, imageUrl = x.Product.ImageUrl, stockQuantity = x.Product.StockQuantity, isFeatured = x.Product.IsFeatured, category = x.Product.Category!.Name, categorySlug = x.Product.Category.Slug })
        .ToList();

        var answer = ranked.Count == 0
            ? "برای اینکه انتخاب دقیق‌تری داشته باشیم، نوع محصول، کاربرد یا حدود بودجه‌ات را کمی بیشتر توضیح بده. می‌توانی از صفحه فروشگاه هم دسته‌بندی‌ها را ببینی."
            : budget.HasValue
                ? $"با توجه به توضیحت، این گزینه‌ها را بررسی کن. بودجه‌ای که از پیام برداشت کردم حداکثر {budget.Value:N0} است؛ قیمت و موجودی نهایی را در صفحه محصول بررسی کن."
                : "بر اساس کلمات و نیازهایی که گفتی، این محصولات می‌توانند نقطه شروع خوبی باشند. اگر کاربرد یا بودجه‌ات را دقیق‌تر بگویی، پیشنهاد را محدودتر می‌کنم.";

        var productContext = ranked.Select(p => new
        {
            p.id, p.name, p.description, p.price, p.tone, p.category,
            p.stockQuantity, p.slug
        }).ToArray();
        var generated = await assistant.GenerateAnswerAsync(prompt, productContext, answer, ct);
        return Ok(new { answer = generated.Answer, products = ranked, engine = generated.Engine, isGenerativeAi = generated.IsGenerativeAi });
    }

    private static string Normalize(string value) => value.Trim().ToLowerInvariant().Replace("ي", "ی").Replace("ك", "ک").Replace("‌", " ").Replace("ۀ", "ه");
    private static IEnumerable<string> Expand(string value)
    {
        foreach (var token in value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(x => x.Length > 1)) yield return token;
        if (value.Contains("بو") || value.Contains("عطر") || value.Contains("رایحه")) { yield return "عطر"; yield return "رایحه"; }
        if (value.Contains("پوست") || value.Contains("کرم") || value.Contains("مراقبت")) { yield return "مراقبت"; yield return "پوست"; }
        if (value.Contains("خانه") || value.Contains("دکور") || value.Contains("شمع")) { yield return "خانه"; yield return "شمع"; }
        if (value.Contains("هدیه") || value.Contains("کادو")) { yield return "هدیه"; yield return "خانه"; yield return "رایحه"; }
    }
    private static decimal? ParseBudget(string value)
    {
        var digits = new string(value.Select(c => c switch { '۰' => '0', '۱' => '1', '۲' => '2', '۳' => '3', '۴' => '4', '۵' => '5', '۶' => '6', '۷' => '7', '۸' => '8', '۹' => '9', _ => c }).Where(char.IsDigit).ToArray());
        if (!decimal.TryParse(digits, out var amount) || amount <= 0) return null;
        if (value.Contains("میلیون")) amount *= 1_000_000;
        else if (value.Contains("هزار")) amount *= 1_000;
        return amount <= 10_000_000_000m ? amount : null;
    }
}

public sealed record AssistantRequest(string Message);
