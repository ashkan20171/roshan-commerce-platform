using Xunit;
using Roshan.Store.Api.Models;
using Roshan.Store.Api.Services;

namespace Roshan.Store.Api.Tests;

public sealed class PaymentGatewayTests
{
    [Fact]
    public async Task UnconfiguredGateway_FailsClosed_AndNeverReturnsRedirectOrReference()
    {
        var gateway = new UnconfiguredPaymentGateway();
        var order = new Order
        {
            Id = 42,
            OrderNumber = "RS-TEST-42",
            Total = 125000m,
            Status = "PendingPayment"
        };

        var result = await gateway.CreateSessionAsync(order, "idempotency-test", CancellationToken.None);

        Assert.False(result.IsConfigured);
        Assert.Equal("ProviderNotConfigured", result.Status);
        Assert.Null(result.RedirectUrl);
        Assert.Null(result.ProviderReference);
        Assert.Equal("PAYMENT_PROVIDER_NOT_CONFIGURED", result.ErrorCode);
    }

    [Fact]
    public void PaymentSessionResult_CanRepresentConfiguredProviderResponse()
    {
        var result = new PaymentSessionResult(
            true,
            "Pending",
            "https://payments.example.test/session/abc",
            "provider-ref-123",
            null,
            "Payment session created.");

        Assert.True(result.IsConfigured);
        Assert.Equal("Pending", result.Status);
        Assert.NotNull(result.RedirectUrl);
        Assert.NotNull(result.ProviderReference);
    }
}
