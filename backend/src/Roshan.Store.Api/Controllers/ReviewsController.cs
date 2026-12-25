using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Route("api/products/{productId:int}/reviews")]
public sealed class ReviewsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(int productId, CancellationToken ct)
    {
        if (!await db.Products.AnyAsync(p => p.Id == productId && p.IsActive, ct)) return NotFound();
        var rows = await db.ProductReviews.AsNoTracking().Where(r => r.ProductId == productId && r.IsApproved)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new ReviewDto(r.Id, r.Rating, r.Title, r.Body, r.Customer!.FullName, r.CreatedAtUtc))
            .ToListAsync(ct);
        return Ok(new { average = rows.Count == 0 ? 0 : Math.Round(rows.Average(x => x.Rating), 1), count = rows.Count, reviews = rows });
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create(int productId, CreateReviewRequest request, CancellationToken ct)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (request.Rating is < 1 or > 5 || string.IsNullOrWhiteSpace(request.Title) || request.Title.Trim().Length > 120 || string.IsNullOrWhiteSpace(request.Body) || request.Body.Trim().Length > 2000)
            return BadRequest(new { message = "امتیاز، عنوان و متن دیدگاه الزامی است." });
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == request.OrderId && o.CustomerId == customerId && o.Status == "Delivered", ct);
        if (order is null || !order.Items.Any(i => i.ProductId == productId))
            return Conflict(new { message = "ثبت دیدگاه فقط برای محصول خریداری‌شده در سفارش تحویل‌شده امکان‌پذیر است." });
        if (await db.ProductReviews.AnyAsync(r => r.CustomerId == customerId && r.ProductId == productId && r.OrderId == request.OrderId, ct))
            return Conflict(new { message = "برای این محصول در این سفارش قبلاً دیدگاه ثبت شده است." });
        db.ProductReviews.Add(new ProductReview { ProductId = productId, CustomerId = customerId, OrderId = request.OrderId,
            Rating = request.Rating, Title = request.Title.Trim(), Body = request.Body.Trim(), IsApproved = false });
        await db.SaveChangesAsync(ct);
        return Ok(new { message = "دیدگاه شما پس از بررسی منتشر خواهد شد." });
    }
}

public sealed record CreateReviewRequest(int OrderId, int Rating, string Title, string Body);
public sealed record ReviewDto(int Id, int Rating, string Title, string Body, string Author, DateTime CreatedAtUtc);
