using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(RoshanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) =>
        Ok(await db.Categories.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Slug, ProductCount = x.Products.Count(p => p.IsActive) })
            .ToListAsync(ct));
}
