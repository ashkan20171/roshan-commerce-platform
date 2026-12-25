using System.Security.Claims;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;
using Roshan.Store.Api.Models;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Controllers;

[ApiController, Authorize, EnableRateLimiting("payments"), Route("api/payments")]
public sealed class PaymentsController(RoshanDbContext db, IPaymentGateway gateway, ILogger<PaymentsController> logger) : ControllerBase
{
    [HttpPost("orders/{orderId:int}/session")]
    public async Task<IActionResult> CreateSession(int orderId, CancellationToken ct)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerId == customerId, ct);
        if (order is null) return NotFound();
        if (order.Status != "PendingPayment") return Conflict(new { message = "این سفارش در وضعیت قابل پرداخت نیست." });

        var clientKey = Request.Headers["Idempotency-Key"].ToString();
        if (string.IsNullOrWhiteSpace(clientKey)) clientKey = Guid.NewGuid().ToString("N");
        if (clientKey.Length > 200) return BadRequest(new { message = "کلید تکرارپذیری بیش از حد طولانی است." });
        var keyMaterial = Encoding.UTF8.GetBytes($"{customerId}:{orderId}:{clientKey}");
        var attemptKey = Convert.ToHexString(SHA256.HashData(keyMaterial));
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var existing = await db.PaymentAttempts.AsNoTracking().FirstOrDefaultAsync(x => x.AttemptKey == attemptKey, ct);
        if (existing is not null)
        {
            var statusCode = existing.Status == "ProviderError" ? StatusCodes.Status502BadGateway :
                existing.Status == "ProviderNotConfigured" ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status202Accepted;
            return StatusCode(statusCode, new
            {
                code = existing.Status == "ProviderError" ? "PAYMENT_PROVIDER_ERROR" : "PAYMENT_ATTEMPT_ALREADY_EXISTS",
                attemptId = existing.Id, attemptKey = existing.AttemptKey, status = existing.Status,
                message = "این کلید قبلاً برای این سفارش استفاده شده است؛ درخواست جدیدی ایجاد نشد."
            });
        }

        var attempt = new PaymentAttempt
        {
            OrderId = order.Id, CustomerId = customerId, Amount = order.Total,
            Provider = gateway.ProviderName, Status = "Initiating", AttemptKey = attemptKey
        };
        db.PaymentAttempts.Add(attempt);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        // Never hold a database transaction open while calling an external payment provider.
        PaymentSessionResult result;
        try
        {
            result = await gateway.CreateSessionAsync(order, attemptKey, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Payment provider session creation failed for order {OrderId}.", order.Id);
            attempt.Status = "ProviderError";
            await db.SaveChangesAsync(ct);
            return StatusCode(StatusCodes.Status502BadGateway, new
            { code = "PAYMENT_PROVIDER_ERROR", attemptId = attempt.Id, attemptKey, message = "ارتباط با ارائه‌دهنده پرداخت ناموفق بود؛ وضعیت مالی سفارش تغییر نکرده است." });
        }

        attempt.Status = result.Status;
        attempt.ProviderReference = result.ProviderReference;
        await db.SaveChangesAsync(ct);

        if (!result.IsConfigured)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            { code = result.ErrorCode, attemptId = attempt.Id, attemptKey, message = result.Message });

        // A real provider adapter must return a verified provider session. No local success state is assigned here.
        return Ok(new { attemptId = attempt.Id, attemptKey, redirectUrl = result.RedirectUrl, status = result.Status, message = result.Message });
    }

    [HttpGet("orders/{orderId:int}")]
    public async Task<IActionResult> OrderAttempts(int orderId, CancellationToken ct)
    {
        var customerId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var ownsOrder = await db.Orders.AnyAsync(x => x.Id == orderId && x.CustomerId == customerId, ct);
        if (!ownsOrder) return NotFound();
        var attempts = await db.PaymentAttempts.AsNoTracking().Where(x => x.OrderId == orderId && x.CustomerId == customerId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.Provider, x.Status, x.Amount, x.Currency, x.CreatedAtUtc }).ToListAsync(ct);
        return Ok(attempts);
    }
}
