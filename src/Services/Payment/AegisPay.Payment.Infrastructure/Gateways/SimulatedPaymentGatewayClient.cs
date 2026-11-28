using AegisPay.Payment.Application.Abstractions;

namespace AegisPay.Payment.Infrastructure.Gateways;

/// <summary>
/// Simulated external payment provider with timeout enforcement and deterministic failure trigger (999.99).
/// </summary>
internal sealed class SimulatedPaymentGatewayClient : IPaymentGatewayClient
{
    private static readonly TimeSpan ProviderTimeout = TimeSpan.FromSeconds(5);

    public async Task<GatewayChargeResult> ChargeAsync(
        Guid orderId,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(ProviderTimeout);

        await Task.Delay(TimeSpan.FromMilliseconds(25), timeoutCts.Token);

        if (amount == 999.99m)
        {
            return new GatewayChargeResult(false, null, "Simulated provider declined transaction.");
        }

        var providerRef = $"SIM-{Guid.NewGuid():N}"[..16].ToUpperInvariant();
        return new GatewayChargeResult(true, providerRef, null);
    }

    public async Task<GatewayChargeResult> RefundAsync(
        string providerReference,
        decimal amount,
        string currency,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(ProviderTimeout);

        await Task.Delay(TimeSpan.FromMilliseconds(25), timeoutCts.Token);

        return new GatewayChargeResult(true, $"REF-{providerReference}", null);
    }

    public async Task<GatewayChargeResult> GetTransactionStatusAsync(
        Guid orderId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(15), cancellationToken);
        var providerRef = $"REC-{idempotencyKey.GetHashCode():X8}";
        return new GatewayChargeResult(true, providerRef, null);
    }
}
