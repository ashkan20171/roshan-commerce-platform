using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Route("api/discovery")]
public sealed class DiscoveryController(RoshanDbContext db) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q, [FromQuery] int take = 24, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2) return Ok(Array.Empty<object>());
        take = Math.Clamp(take, 1, 40);
        var normalized = Normalize(q);
        var terms = Expand(normalized).Distinct().Take(8).ToArray();
        var products = await db.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.StockQuantity > 0)
            .OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAtUtc).Take(500)
            .Select(p => new { Product = p, CategoryName = p.Category!.Name })
            .ToListAsync(ct);
        var ranked = products.Select(x => new
        {
            x.Product,
            Score = terms.Sum(term =>
                (Normalize(x.Product.Name).Contains(term) ? 5 : 0) +
                (Normalize(x.Product.Description).Contains(term) ? 2 : 0) +
                (Normalize(x.CategoryName).Contains(term) ? 3 : 0) +
                (Normalize(x.Product.Tone).Contains(term) ? 1 : 0))
        }).Where(x => x.Score > 0).OrderByDescending(x => x.Score).ThenByDescending(x => x.Product.IsFeatured).Take(take)
          .Select(x => new { id = x.Product.Id, name = x.Product.Name, slug = x.Product.Slug, description = x.Product.Description, price = x.Product.Price, compareAtPrice = x.Product.CompareAtPrice, tone = x.Product.Tone, imageUrl = x.Product.ImageUrl, stockQuantity = x.Product.StockQuantity, isFeatured = x.Product.IsFeatured, category = x.Product.Category!.Name, categorySlug = x.Product.Category.Slug, relevance = x.Score })
          .ToList();
        return Ok(ranked);
    }

    [AllowAnonymous]
    [HttpGet("recommendations")]
    public async Task<IActionResult> Recommendations([FromQuery] int take = 8, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 20);
        var query = db.Products.AsNoTracking().Include(p => p.Category).Where(p => p.IsActive && p.StockQuantity > 0);
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId))
        {
            var preferredCategories = await db.OrderItems.AsNoTracking().Where(i => i.Order!.CustomerId == customerId && (i.Order.Status == "Paid" || i.Order.Status == "Processing" || i.Order.Status == "Shipped" || i.Order.Status == "Delivered"))
                .GroupBy(i => i.Product!.CategoryId).Select(g => new { CategoryId = g.Key, Count = g.Sum(x => x.Quantity) })
                .OrderByDescending(x => x.Count).Select(x => x.CategoryId).Take(3).ToListAsync(ct);
            if (preferredCategories.Count > 0) query = query.OrderByDescending(p => preferredCategories.Contains(p.CategoryId)).ThenByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAtUtc);
            else query = query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAtUtc);
        }
        else query = query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAtUtc);
        var result = await query.Take(take).Select(p => new { id = p.Id, name = p.Name, slug = p.Slug, description = p.Description, price = p.Price, compareAtPrice = p.CompareAtPrice, tone = p.Tone, imageUrl = p.ImageUrl, stockQuantity = p.StockQuantity, isFeatured = p.IsFeatured, category = p.Category!.Name, categorySlug = p.Category.Slug }).ToListAsync(ct);
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("campaigns")]
    public async Task<IActionResult> Campaigns(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return Ok(await db.MarketingCampaigns.AsNoTracking().Where(x => x.IsActive && x.StartsAtUtc <= now && x.EndsAtUtc >= now)
            .OrderBy(x => x.EndsAtUtc).Select(x => new { x.Id, x.Title, x.Subtitle, x.Description, x.ImageUrl, x.CouponCode, x.CallToAction, x.TargetUrl, x.EndsAtUtc }).ToListAsync(ct));
    }

    private static string Normalize(string value) => value.Trim().ToLowerInvariant().Replace("ي", "ی").Replace("ك", "ک").Replace("‌", " ");
    private static IEnumerable<string> Expand(string value)
    {
        foreach (var token in value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) yield return token;
        if (value.Contains("بو") || value.Contains("عطر") || value.Contains("رایحه")) { yield return "عطر"; yield return "رایحه"; }
        if (value.Contains("پوست") || value.Contains("کرم") || value.Contains("مراقبت")) { yield return "مراقبت"; yield return "کرم"; }
        if (value.Contains("خانه") || value.Contains("دکور") || value.Contains("شمع")) { yield return "خانه"; yield return "شمع"; }
        if (value.Contains("هدیه") || value.Contains("کادو")) { yield return "هدیه"; yield return "خانه"; yield return "رایحه"; yield return "مراقبت"; yield return "نوشت افزار"; }
    }
}

[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/admin/campaigns")]
public sealed class AdminCampaignsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await db.MarketingCampaigns.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(200).ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(CampaignRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 120 || request.EndsAtUtc <= request.StartsAtUtc || request.TargetUrl is null || !request.TargetUrl.StartsWith('/') || request.TargetUrl.StartsWith("//"))
            return BadRequest(new { message = "اطلاعات کمپین معتبر نیست." });
        var item = new MarketingCampaign { Title = request.Title.Trim(), Subtitle = request.Subtitle?.Trim() ?? "", Description = request.Description?.Trim() ?? "", ImageUrl = request.ImageUrl, CouponCode = request.CouponCode?.Trim().ToUpperInvariant(), CallToAction = string.IsNullOrWhiteSpace(request.CallToAction) ? "مشاهده محصولات" : request.CallToAction.Trim(), TargetUrl = request.TargetUrl, StartsAtUtc = request.StartsAtUtc, EndsAtUtc = request.EndsAtUtc, IsActive = request.IsActive };
        db.MarketingCampaigns.Add(item); await db.SaveChangesAsync(ct); return Ok(new { item.Id });
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, [FromBody] bool isActive, CancellationToken ct)
    {
        var item = await db.MarketingCampaigns.FindAsync([id], ct); if (item is null) return NotFound(); item.IsActive = isActive; await db.SaveChangesAsync(ct); return NoContent();
    }
}

public sealed record CampaignRequest(string Title, string? Subtitle, string? Description, string? ImageUrl, string? CouponCode, string? CallToAction, string TargetUrl, DateTime StartsAtUtc, DateTime EndsAtUtc, bool IsActive = true);


[ApiController]
[Authorize(Policy = "AdminOnly")]
[Route("api/admin/marketing/analytics")]
public sealed class AdminMarketingAnalyticsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddDays(-30);
        var eligible = db.Orders.AsNoTracking().Where(o => o.CreatedAtUtc >= since && (o.Status == "Paid" || o.Status == "Processing" || o.Status == "Shipped" || o.Status == "Delivered"));
        var revenue = await eligible.SumAsync(o => (decimal?)o.Total, ct) ?? 0m;
        var orders = await eligible.CountAsync(ct);
        var topProducts = await db.OrderItems.AsNoTracking().Where(i => i.Order!.CreatedAtUtc >= since && (i.Order.Status == "Paid" || i.Order.Status == "Processing" || i.Order.Status == "Shipped" || i.Order.Status == "Delivered"))
            .GroupBy(i => new { i.ProductId, i.ProductName }).Select(g => new { g.Key.ProductId, g.Key.ProductName, Units = g.Sum(x => x.Quantity), Sales = g.Sum(x => x.UnitPrice * x.Quantity) })
            .OrderByDescending(x => x.Units).Take(10).ToListAsync(ct);
        return Ok(new { fromUtc = since, toUtc = DateTime.UtcNow, revenue, orders, averageOrderValue = orders == 0 ? 0 : revenue / orders, topProducts });
    }
}
