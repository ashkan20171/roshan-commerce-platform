using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize]
[Route("api/account/vendor-returns")]
public sealed class CustomerVendorReturnsController(RoshanDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var customerId = CustomerId;
        return Ok(await db.VendorReturnCases.AsNoTracking().Where(x => x.CustomerId == customerId).OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.VendorOrderGroupId, VendorName = x.VendorOrderGroup!.Vendor!.StoreName, OrderNumber = x.VendorOrderGroup!.Order!.OrderNumber,
                x.Reason, x.Status, x.ResolutionNote, x.CreatedAtUtc }).ToListAsync(ct));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateVendorReturn request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 1000) return BadRequest(new { message = "دلیل مرجوعی الزامی است." });
        var group = await db.VendorOrderGroups.Include(x => x.Order).FirstOrDefaultAsync(x => x.Id == request.VendorOrderGroupId && x.Order!.CustomerId == CustomerId, ct);
        if (group is null) return NotFound();
        if (group.Status != "Delivered") return Conflict(new { message = "درخواست مرجوعی فقط برای مرسوله تحویل‌شده قابل ثبت است." });
        if (await db.VendorReturnCases.AnyAsync(x => x.VendorOrderGroupId == group.Id && x.CustomerId == CustomerId && x.Status != "Rejected", ct))
            return Conflict(new { message = "برای این بخش از سفارش درخواست مرجوعی فعال یا پذیرفته‌شده وجود دارد." });
        var item = new VendorReturnCase { VendorOrderGroupId = group.Id, VendorId = group.VendorId, CustomerId = CustomerId, Reason = request.Reason.Trim() };
        db.VendorReturnCases.Add(item); await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(List), new { item.Id, item.Status, item.CreatedAtUtc });
    }

    private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

public sealed record CreateVendorReturn(int VendorOrderGroupId, string Reason);
