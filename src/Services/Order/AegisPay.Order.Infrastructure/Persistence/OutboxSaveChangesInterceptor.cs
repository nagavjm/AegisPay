using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Order.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AegisPay.Order.Infrastructure.Persistence;

/// <summary>
/// Converts domain events from AggregateRoots into OutboxMessages within the same SQL transaction.
/// </summary>
public sealed class OutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is OrderDbContext db)
        {
            EnqueueOutboxMessages(db);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void EnqueueOutboxMessages(OrderDbContext db)
    {
        var aggregates = db.ChangeTracker
            .Entries<AggregateRoot>()
            .Select(e => e.Entity)
            .Where(a => a.DomainEvents.Count > 0)
            .ToList();

        foreach (var aggregate in aggregates)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
            {
                OutboxMessage? outbox = domainEvent switch
                {
                    OrderCreatedDomainEvent created when aggregate is Domain.Order order => new OutboxMessage(
                        created.EventId,
                        ServiceBusTopics.Orders,
                        nameof(OrderCreatedIntegrationEvent),
                        JsonSerializer.Serialize(new OrderCreatedIntegrationEvent(
                            created.EventId,
                            created.OccurredOnUtc,
                            created.OrderId.ToString("N"),
                            created.OrderId,
                            created.CustomerId,
                            created.TotalAmount,
                            created.Currency,
                            order.Items.Select(i => new OrderCreatedItemContract(i.ProductId, i.Quantity, i.UnitPrice)).ToList())),
                        created.OrderId.ToString("N"),
                        created.OccurredOnUtc),

                    OrderCancelledDomainEvent cancelled => new OutboxMessage(
                        cancelled.EventId,
                        ServiceBusTopics.Orders,
                        nameof(OrderCancelledIntegrationEvent),
                        JsonSerializer.Serialize(new OrderCancelledIntegrationEvent(
                            cancelled.EventId,
                            cancelled.OccurredOnUtc,
                            cancelled.OrderId.ToString("N"),
                            cancelled.OrderId,
                            cancelled.Reason)),
                        cancelled.OrderId.ToString("N"),
                        cancelled.OccurredOnUtc),

                    OrderConfirmedDomainEvent confirmed => new OutboxMessage(
                        confirmed.EventId,
                        ServiceBusTopics.Orders,
                        nameof(OrderConfirmedIntegrationEvent),
                        JsonSerializer.Serialize(new OrderConfirmedIntegrationEvent(
                            confirmed.EventId,
                            confirmed.OccurredOnUtc,
                            confirmed.OrderId.ToString("N"),
                            confirmed.OrderId,
                            confirmed.CustomerId,
                            confirmed.TotalAmount,
                            confirmed.Currency)),
                        confirmed.OrderId.ToString("N"),
                        confirmed.OccurredOnUtc),

                    _ => null
                };

                if (outbox is not null)
                {
                    db.OutboxMessages.Add(outbox);
                }
            }

            aggregate.ClearDomainEvents();
        }
    }
}
