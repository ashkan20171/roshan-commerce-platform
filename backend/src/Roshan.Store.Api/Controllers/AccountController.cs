using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
public sealed class AccountController(RoshanDbContext db) : ControllerBase
{
    [HttpGet("loyalty")]
    public async Task<IActionResult> Loyalty(CancellationToken ct)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var transactions = await db.LoyaltyTransactions.AsNoTracking().Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedAtUtc).Take(100)
            .Select(x => new { x.PointsDelta, x.Type, x.Description, x.CreatedAtUtc }).ToListAsync(ct);
        return Ok(new { balance = transactions.Sum(x => x.PointsDelta), transactions });
    }
}
