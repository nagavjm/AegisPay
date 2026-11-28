using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Order.Infrastructure.Messaging;
using AegisPay.Order.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AegisPay.UnitTests;

public sealed class MessagingOutboxTests
{
    private sealed class CapturingPublisher : IEventBusPublisher
    {
        public List<(string Topic, string EventType, Guid MessageId)> Published { get; } = [];

        public Task PublishAsync(
            string topic, string eventType, string payload, Guid messageId, string correlationId, CancellationToken cancellationToken = default)
        {
            Published.Add((topic, eventType, messageId));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task SavingOrder_WritesOutboxMessage_AndOutboxWorkerPublishesIt()
    {
        var publisher = new CapturingPublisher();
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IEventBusPublisher>(publisher);
        services.AddScoped<AuditingInterceptor>();
        services.AddScoped<OutboxSaveChangesInterceptor>();

        var dbName = Guid.NewGuid().ToString("N");
        services.AddDbContext<OrderDbContext>((sp, options) =>
        {
            options.UseInMemoryDatabase(dbName)
                .AddInterceptors(
                    sp.GetRequiredService<AuditingInterceptor>(),
                    sp.GetRequiredService<OutboxSaveChangesInterceptor>());
        });

        using var sp = services.BuildServiceProvider();

        using (var scope = sp.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
            var order = Order.Domain.Order.Create(
                Guid.NewGuid(),
                "USD",
                [(Guid.NewGuid(), "Dock", 120m, 1)],
                DateTime.UtcNow);

            db.Orders.Add(order);
            await db.SaveChangesAsync();

            Assert.Single(db.OutboxMessages);
            Assert.Null(db.OutboxMessages.Single().ProcessedOnUtc);
        }

        var worker = new OutboxPublisherWorker(
            sp.GetRequiredService<IServiceScopeFactory>(),
            publisher,
            TimeProvider.System,
            NullLogger<OutboxPublisherWorker>.Instance);

        var count = await worker.PublishPendingBatchAsync(CancellationToken.None);
        Assert.Equal(1, count);
        Assert.Single(publisher.Published);
        Assert.Equal(nameof(OrderCreatedIntegrationEvent), publisher.Published[0].EventType);

        using (var verifyScope = sp.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<OrderDbContext>();
            Assert.NotNull(db.OutboxMessages.Single().ProcessedOnUtc);
        }
    }
}
