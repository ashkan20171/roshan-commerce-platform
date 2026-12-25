using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Roshan.Store.Api.Data;

namespace Roshan.Store.Api.Services;

public interface IOrderNotificationService
{
    Task SendOrderConfirmationAsync(int orderId, CancellationToken cancellationToken);
}

public sealed class OrderNotificationService(
    RoshanDbContext db,
    IConfiguration configuration,
    ILogger<OrderNotificationService> logger) : IOrderNotificationService
{
    public async Task SendOrderConfirmationAsync(int orderId, CancellationToken cancellationToken)
    {
        var host = configuration["Email:SmtpHost"];
        var from = configuration["Email:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
        {
            logger.LogInformation("Order confirmation email skipped because SMTP is not configured. OrderId: {OrderId}", orderId);
            return;
        }

        try
        {
            var order = await db.Orders.AsNoTracking().Include(x => x.Customer)
                .FirstOrDefaultAsync(x => x.Id == orderId, cancellationToken);
            if (order?.Customer is null) return;
            using var message = new MailMessage(from, order.Customer.Email)
            {
                Subject = $"تأیید ثبت سفارش {order.OrderNumber} - روشن",
                Body = $"سلام {order.Customer.FullName}،\n\nسفارش شما با شماره {order.OrderNumber} ثبت شد. مبلغ سفارش: {order.Total:N0} تومان.\nوضعیت فعلی: در انتظار پرداخت.\n\nفروشگاه روشن",
                IsBodyHtml = false
            };
            using var client = new SmtpClient(host, configuration.GetValue<int>("Email:SmtpPort", 587))
            {
                EnableSsl = configuration.GetValue<bool>("Email:EnableSsl", true),
                Timeout = 10000
            };
            var username = configuration["Email:Username"];
            var password = configuration["Email:Password"];
            if (!string.IsNullOrWhiteSpace(username)) client.Credentials = new NetworkCredential(username, password);
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Order confirmation email could not be sent. OrderId: {OrderId}", orderId);
        }
    }
}
