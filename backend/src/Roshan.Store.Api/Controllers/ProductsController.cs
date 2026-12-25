using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Contracts;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> GetAll(
        [FromQuery] string? q, [FromQuery] string? category,
        [FromQuery] decimal? minPrice, [FromQuery] decimal? maxPrice,
        [FromQuery] string sort = "popular", [FromQuery] int page = 1,
        [FromQuery] int pageSize = 24, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Products.AsNoTracking().Include(p => p.Category).Where(p => p.IsActive && (p.VendorId == null || p.VendorApprovalStatus == "Approved"));
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(p => p.Name.Contains(q) || p.Description.Contains(q));
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category!.Slug == category);
        if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);

        query = sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAtUtc)
        };

        var products = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Ok(products.Select(ToDto).ToList());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive && (p.VendorId == null || p.VendorApprovalStatus == "Approved"), ct);
        return product is null ? NotFound() : Ok(ToDto(product));
    }

    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<ProductDto>> GetBySlug(string slug, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking().Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive && (p.VendorId == null || p.VendorApprovalStatus == "Approved"), ct);
        return product is null ? NotFound() : Ok(ToDto(product));
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(ProductUpsertRequest request, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
            return BadRequest(new { message = "دسته‌بندی معتبر نیست." });
        var product = new Product();
        Apply(product, request);
        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        await db.Entry(product).Reference(p => p.Category).LoadAsync(ct);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, ToDto(product));
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductUpsertRequest request, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct);
        if (product is null) return NotFound();
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
            return BadRequest(new { message = "دسته‌بندی معتبر نیست." });
        Apply(product, request);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    private static ProductDto ToDto(Product p) => new(p.Id, p.Name, p.Slug, p.Description,
        p.Price, p.CompareAtPrice, p.Tone, p.ImageUrl, p.StockQuantity,
        p.IsFeatured, p.Category?.Name ?? "", p.Category?.Slug ?? "");

    private static void Apply(Product p, ProductUpsertRequest r)
    {
        p.Name = r.Name.Trim(); p.Slug = r.Slug.Trim().ToLowerInvariant();
        p.Description = r.Description?.Trim() ?? ""; p.Price = r.Price;
        p.CompareAtPrice = r.CompareAtPrice; p.Tone = r.Tone?.Trim() ?? "";
        p.ImageUrl = r.ImageUrl; p.StockQuantity = r.StockQuantity;
        p.IsActive = r.IsActive; p.IsFeatured = r.IsFeatured; p.CategoryId = r.CategoryId;
    }
}
