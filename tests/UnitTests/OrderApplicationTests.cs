using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Application;
using AegisPay.Order.Application.Orders.CancelOrder;
using AegisPay.Order.Application.Orders.CreateOrder;
using AegisPay.Order.Application.Orders.GetOrderById;
using AegisPay.Order.Domain;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.UnitTests;

public sealed class OrderApplicationTests
{
    private sealed class InMemoryOrderRepository : IOrderRepository
    {
        private readonly Dictionary<Guid, Order.Domain.Order> _store = [];

        public Task AddAsync(Order.Domain.Order order, CancellationToken cancellationToken = default)
        {
            _store[order.Id] = order;
            return Task.CompletedTask;
        }

        public Task<Order.Domain.Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.GetValueOrDefault(id));

        public Task<Order.Domain.Order?> GetByIdReadOnlyAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.GetValueOrDefault(id));

        public Task<Order.Domain.Order?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.Values.FirstOrDefault(o => o.IdempotencyKey == idempotencyKey));
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveCount { get; private set; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.FromResult(1);
        }
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
        services.AddSingleton<IUnitOfWork, FakeUnitOfWork>();
        services.AddOrderApplication();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task CreateGetAndCancelOrder_ThroughMediatR_Succeeds()
    {
        using var sp = BuildProvider();
        var sender = sp.GetRequiredService<ISender>();

        var created = await sender.Send(new CreateOrderCommand(
            Guid.NewGuid(),
            "USD",
            [new CreateOrderItemRequest(Guid.NewGuid(), "Monitor", 300m, 2)]));

        Assert.Equal(600m, created.TotalAmount);
        Assert.Equal("Pending", created.Status);

        var fetched = await sender.Send(new GetOrderByIdQuery(created.Id));
        Assert.Equal(created.Id, fetched.Id);

        var cancelResult = await sender.Send(new CancelOrderCommand(created.Id, "Duplicate order"));
        Assert.True(cancelResult.IsSuccess);
    }

    [Fact]
    public async Task CreateOrder_InvalidCommand_ThrowsValidationDomainException()
    {
        using var sp = BuildProvider();
        var sender = sp.GetRequiredService<ISender>();

        await Assert.ThrowsAsync<DomainException>(() =>
            sender.Send(new CreateOrderCommand(Guid.Empty, "US", [])));
    }
}
