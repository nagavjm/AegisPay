using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Order.Application;
using AegisPay.Order.Domain;
using AegisPay.Order.Infrastructure.Messaging;
using AegisPay.Order.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.UnitTests;

public sealed class OrderSagaTests
{
    private sealed class EfOrderRepository(OrderDbContext db) : IOrderRepository
    {
        public async Task AddAsync(Order.Domain.Order order, CancellationToken cancellationToken = default) =>
            await db.Orders.AddAsync(order, cancellationToken);

        public Task<Order.Domain.Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        public Task<Order.Domain.Order?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
            db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        public Task<Order.Domain.Order?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<OrderDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString("N")));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<OrderDbContext>());
        services.AddScoped<IOrderRepository, EfOrderRepository>();
        services.AddOrderApplication();
        services.AddScoped<OrderSagaInboxProcessor>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Saga_HappyPath_AndDuplicateInboxDeduplication_Succeeds()
    {
        using var sp = BuildProvider();
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var processor = scope.ServiceProvider.GetRequiredService<OrderSagaInboxProcessor>();

        var order = Order.Domain.Order.Create(
            Guid.NewGuid(),
            "USD",
            [(Guid.NewGuid(), "Desk", 200m, 1)],
            DateTime.UtcNow);
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var invEvt = new InventoryReservedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, order.Id.ToString("N"), order.Id, order.CustomerId, 200m, "USD");

        var first = await processor.ProcessEventAsync(
            invEvt.EventId, nameof(InventoryReservedIntegrationEvent), JsonSerializer.Serialize(invEvt));
        var duplicate = await processor.ProcessEventAsync(
            invEvt.EventId, nameof(InventoryReservedIntegrationEvent), JsonSerializer.Serialize(invEvt));

        Assert.True(first);
        Assert.False(duplicate);
        Assert.Equal(OrderStatus.InventoryReserved, order.Status);

        var payEvt = new PaymentSucceededIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, order.Id.ToString("N"), order.Id, Guid.NewGuid(), 200m, "USD");
        await processor.ProcessEventAsync(
            payEvt.EventId, nameof(PaymentSucceededIntegrationEvent), JsonSerializer.Serialize(payEvt));

        Assert.Equal(OrderStatus.Paid, order.Status);
    }

    [Fact]
    public async Task Saga_PaymentFailed_MarksOrderFailed()
    {
        using var sp = BuildProvider();
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var processor = scope.ServiceProvider.GetRequiredService<OrderSagaInboxProcessor>();

        var order = Order.Domain.Order.Create(
            Guid.NewGuid(),
            "USD",
            [(Guid.NewGuid(), "Chair", 150m, 1)],
            DateTime.UtcNow);
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var invEvt = new InventoryReservedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, order.Id.ToString("N"), order.Id, order.CustomerId, 150m, "USD");
        await processor.ProcessEventAsync(
            invEvt.EventId, nameof(InventoryReservedIntegrationEvent), JsonSerializer.Serialize(invEvt));

        var payFailEvt = new PaymentFailedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, order.Id.ToString("N"), order.Id, "Insufficient funds");
        await processor.ProcessEventAsync(
            payFailEvt.EventId, nameof(PaymentFailedIntegrationEvent), JsonSerializer.Serialize(payFailEvt));

        Assert.Equal(OrderStatus.Failed, order.Status);
        Assert.Equal("Insufficient funds", order.FailureReason);
    }
}
