using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Contracts;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/orders")]
public sealed class OrdersController(RoshanDbContext db, IOrderService orderService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequest request, CancellationToken ct)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try
        {
            var order = await orderService.CreateAsync(customerId, request, ct);
            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/returns")]
    public async Task<IActionResult> RequestReturn(int id, ReturnRequestBody request, CancellationToken ct)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var order = await db.Orders.FirstOrDefaultAsync(x => x.Id == id && x.CustomerId == customerId, ct);
        if (order is null) return NotFound();
        if (order.Status is not ("Delivered" or "Shipped")) return Conflict(new { message = "برای این سفارش در حال حاضر امکان ثبت درخواست مرجوعی وجود ندارد." });
        if (await db.ReturnRequests.AnyAsync(x => x.OrderId == id && x.CustomerId == customerId, ct)) return Conflict(new { message = "برای این سفارش قبلاً درخواست مرجوعی ثبت شده است." });
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 1000) return BadRequest(new { message = "علت مرجوعی الزامی است." });
        db.ReturnRequests.Add(new Roshan.Store.Api.Models.ReturnRequest { OrderId = id, CustomerId = customerId, Reason = request.Reason.Trim() });
        await db.SaveChangesAsync(ct); return Ok(new { message = "درخواست مرجوعی ثبت شد." });
    }

    [HttpGet]
    public async Task<IActionResult> GetMine(CancellationToken ct)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var orders = await db.Orders.AsNoTracking().Where(x => x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedAtUtc).Include(x => x.Items)
            .Select(x => new OrderDto(x.Id, x.OrderNumber, x.CreatedAtUtc, x.Status, x.Subtotal,
                x.ShippingCost, x.Total, x.RecipientName, x.ShippingAddress,
                x.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity)).ToList(),
                x.ShippingProvider, x.TrackingNumber, x.ShippedAtUtc, x.DeliveredAtUtc))
            .ToListAsync(ct);
        return Ok(orders);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetById(int id, CancellationToken ct)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var order = await db.Orders.AsNoTracking().Include(x => x.Items)
            .Where(x => x.Id == id && x.CustomerId == customerId)
            .Select(x => new OrderDto(x.Id, x.OrderNumber, x.CreatedAtUtc, x.Status, x.Subtotal,
                x.ShippingCost, x.Total, x.RecipientName, x.ShippingAddress,
                x.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity)).ToList(),
                x.ShippingProvider, x.TrackingNumber, x.ShippedAtUtc, x.DeliveredAtUtc))
            .FirstOrDefaultAsync(ct);
        return order is null ? NotFound() : Ok(order);
    }
}

public sealed record ReturnRequestBody(string Reason);
