using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Payment.Application;
using AegisPay.Payment.Application.Abstractions;
using AegisPay.Payment.Application.Payments.ProcessPayment;
using AegisPay.Payment.Application.Payments.RefundPayment;
using AegisPay.Payment.Domain;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.UnitTests;

public sealed class PaymentApplicationTests
{
    private sealed class InMemoryPaymentRepository : IPaymentRepository
    {
        private readonly Dictionary<Guid, PaymentTransaction> _byId = [];

        public Task AddAsync(PaymentTransaction payment, CancellationToken cancellationToken = default)
        {
            _byId[payment.Id] = payment;
            return Task.CompletedTask;
        }

        public Task<PaymentTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_byId.GetValueOrDefault(id));

        public Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_byId.Values.FirstOrDefault(p => p.IdempotencyKey == idempotencyKey));
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    private sealed class StubGatewayClient : IPaymentGatewayClient
    {
        public int ChargeCalls { get; private set; }

        public Task<GatewayChargeResult> ChargeAsync(
            Guid orderId, decimal amount, string currency, string idempotencyKey, CancellationToken cancellationToken = default)
        {
            ChargeCalls++;
            return Task.FromResult(amount == 999.99m
                ? new GatewayChargeResult(false, null, "Card declined")
                : new GatewayChargeResult(true, "SIM-OK-001", null));
        }

        public Task<GatewayChargeResult> RefundAsync(
            string providerReference, decimal amount, string currency, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GatewayChargeResult(true, $"REF-{providerReference}", null));

        public Task<GatewayChargeResult> GetTransactionStatusAsync(
            Guid orderId, string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GatewayChargeResult(true, "SIM-REC-001", null));
    }

    private static (ServiceProvider Provider, StubGatewayClient Gateway) BuildProvider()
    {
        var services = new ServiceCollection();
        var gateway = new StubGatewayClient();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPaymentRepository, InMemoryPaymentRepository>();
        services.AddSingleton<IUnitOfWork, FakeUnitOfWork>();
        services.AddSingleton<IPaymentGatewayClient>(gateway);
        services.AddPaymentApplication();
        return (services.BuildServiceProvider(), gateway);
    }

    [Fact]
    public async Task ProcessPayment_WithDuplicateIdempotencyKey_DoesNotDoubleCharge()
    {
        var (sp, gateway) = BuildProvider();
        using var _ = sp;
        var sender = sp.GetRequiredService<ISender>();

        var cmd = new ProcessPaymentCommand(Guid.NewGuid(), Guid.NewGuid(), 250m, "USD", "key-abc-123");

        var first = await sender.Send(cmd);
        var second = await sender.Send(cmd);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal("Succeeded", second.Status);
        Assert.Equal(1, gateway.ChargeCalls);
    }

    [Fact]
    public async Task ProcessPayment_WhenGatewayDeclines_MarksPaymentFailed()
    {
        var (sp, _) = BuildProvider();
        using var _ = sp;
        var sender = sp.GetRequiredService<ISender>();

        var result = await sender.Send(new ProcessPaymentCommand(
            Guid.NewGuid(), Guid.NewGuid(), 999.99m, "USD", "key-decline-1"));

        Assert.Equal("Failed", result.Status);
        Assert.Equal("Card declined", result.FailureReason);
    }

    [Fact]
    public async Task RefundPayment_SucceededPayment_Succeeds()
    {
        var (sp, _) = BuildProvider();
        using var _ = sp;
        var sender = sp.GetRequiredService<ISender>();

        var payment = await sender.Send(new ProcessPaymentCommand(
            Guid.NewGuid(), Guid.NewGuid(), 100m, "USD", "key-refund-1"));

        var refundResult = await sender.Send(new RefundPaymentCommand(payment.Id, "Customer requested"));
        Assert.True(refundResult.IsSuccess);
    }
}
