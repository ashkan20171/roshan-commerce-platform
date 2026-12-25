using System.Security.Claims;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize, Route("api/account/refunds")]
public sealed class CustomerRefundsController(RoshanDbContext db) : ControllerBase
{
    private int CustomerId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) => Ok(await db.RefundRequests.AsNoTracking()
        .Where(x => x.CustomerId == CustomerId).OrderByDescending(x => x.CreatedAtUtc)
        .Select(x => new { x.Id, x.OrderId, OrderNumber = x.Order!.OrderNumber, x.Amount, x.Currency, x.Reason, x.Status, x.AdminNote, x.CreatedAtUtc, x.RefundedAtUtc })
        .ToListAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateRefundRequest request, CancellationToken ct)
    {
        if (request.Amount <= 0 || request.Amount > 1_000_000_000m || string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > 1000)
            return BadRequest(new { message = "مبلغ یا توضیحات درخواست بازپرداخت معتبر نیست." });
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var order = await db.Orders.FirstOrDefaultAsync(x => x.Id == request.OrderId && x.CustomerId == CustomerId, ct);
        if (order is null) return NotFound();
        var successfulPayment = await db.PaymentAttempts.Where(x => x.OrderId == order.Id && x.CustomerId == CustomerId &&
            (x.Status == "Succeeded" || x.Status == "Paid" || x.Status == "Completed"))
            .OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync(ct);
        if (successfulPayment is null) return Conflict(new { message = "برای این سفارش پرداخت موفق ثبت نشده است؛ امکان ایجاد درخواست بازپرداخت وجود ندارد." });
        var alreadyRequested = await db.RefundRequests.Where(x => x.OrderId == order.Id && x.CustomerId == CustomerId &&
            x.Status != "Rejected").SumAsync(x => (decimal?)x.Amount, ct) ?? 0m;
        if (request.Amount + alreadyRequested > successfulPayment.Amount)
            return Conflict(new { message = "مجموع درخواست‌های بازپرداخت از مبلغ پرداخت موفق بیشتر می‌شود." });
        var refund = new RefundRequest { OrderId = order.Id, CustomerId = CustomerId, PaymentAttemptId = successfulPayment.Id,
            Amount = decimal.Round(request.Amount, 2), Currency = successfulPayment.Currency, Reason = request.Reason.Trim() };
        db.RefundRequests.Add(refund);
        await db.SaveChangesAsync(ct); await tx.CommitAsync(ct);
        return StatusCode(StatusCodes.Status201Created, new { refund.Id, refund.Status, refund.Amount, refund.Currency,
            message = "درخواست ثبت شد و پس از بررسی، در صورت تأیید باید از طریق ارائه‌دهنده پرداخت بازپرداخت شود." });
    }
}

public sealed record CreateRefundRequest(int OrderId, decimal Amount, string Reason);
