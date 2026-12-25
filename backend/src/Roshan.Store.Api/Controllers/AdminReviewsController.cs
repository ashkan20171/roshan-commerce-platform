using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize(Policy = "AdminOnly"), Route("api/admin/reviews")]
public sealed class AdminReviewsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await db.ProductReviews.AsNoTracking()
        .Include(r => r.Product).Include(r => r.Customer).OrderByDescending(r => r.CreatedAtUtc)
        .Select(r => new { r.Id, r.ProductId, ProductName = r.Product!.Name, r.Customer!.FullName, r.Rating, r.Title, r.Body, r.IsApproved, r.CreatedAtUtc }).ToListAsync(ct));

    [HttpPatch("{id:int}/moderation")]
    public async Task<IActionResult> Moderate(int id, ReviewModerationRequest request, CancellationToken ct)
    {
        var review = await db.ProductReviews.FindAsync([id], ct);
        if (review is null) return NotFound();
        review.IsApproved = request.IsApproved;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
}
public sealed record ReviewModerationRequest(bool IsApproved);
