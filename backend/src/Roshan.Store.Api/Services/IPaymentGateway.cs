namespace Roshan.Store.Api.Services;

using Roshan.Store.Api.Models;

public interface IPaymentGateway
{
    string ProviderName { get; }
    Task<PaymentSessionResult> CreateSessionAsync(Order order, string idempotencyKey, CancellationToken cancellationToken);
}

public sealed record PaymentSessionResult(bool IsConfigured, string Status, string? RedirectUrl, string? ProviderReference, string? ErrorCode, string Message);

/// <summary>Fail-closed gateway used until a merchant selects a provider and its official adapter is implemented.</summary>
public sealed class UnconfiguredPaymentGateway : IPaymentGateway
{
    public string ProviderName => "Unconfigured";

    public Task<PaymentSessionResult> CreateSessionAsync(Order order, string idempotencyKey, CancellationToken cancellationToken)
        => Task.FromResult(new PaymentSessionResult(false, "ProviderNotConfigured", null, null,
            "PAYMENT_PROVIDER_NOT_CONFIGURED", "درگاه پرداخت هنوز انتخاب و پیکربندی نشده است؛ هیچ وجهی دریافت نشده است."));
}
