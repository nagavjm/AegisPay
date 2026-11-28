namespace AegisPay.Payment.Application.Abstractions;

public sealed record GatewayChargeResult(bool Succeeded, string? ProviderReference, string? FailureReason);

public interface IPaymentGatewayClient
{
    Task<GatewayChargeResult> ChargeAsync(
        Guid orderId,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<GatewayChargeResult> RefundAsync(
        string providerReference,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default);

    Task<GatewayChargeResult> GetTransactionStatusAsync(
        Guid orderId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}
