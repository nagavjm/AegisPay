using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Payment.Domain;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AegisPay.Payment.Infrastructure.Persistence;

public sealed class PaymentOutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is PaymentDbContext db)
        {
            EnqueueOutboxMessages(db);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void EnqueueOutboxMessages(PaymentDbContext db)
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
                    PaymentSucceededDomainEvent succeeded => new OutboxMessage(
                        succeeded.EventId,
                        ServiceBusTopics.Payments,
                        nameof(PaymentSucceededIntegrationEvent),
                        JsonSerializer.Serialize(new PaymentSucceededIntegrationEvent(
                            succeeded.EventId,
                            succeeded.OccurredOnUtc,
                            succeeded.OrderId.ToString("N"),
                            succeeded.OrderId,
                            succeeded.PaymentId,
                            succeeded.Amount,
                            succeeded.Currency)),
                        succeeded.OrderId.ToString("N"),
                        succeeded.OccurredOnUtc),

                    PaymentFailedDomainEvent failed => new OutboxMessage(
                        failed.EventId,
                        ServiceBusTopics.Payments,
                        nameof(PaymentFailedIntegrationEvent),
                        JsonSerializer.Serialize(new PaymentFailedIntegrationEvent(
                            failed.EventId,
                            failed.OccurredOnUtc,
                            failed.OrderId.ToString("N"),
                            failed.OrderId,
                            failed.Reason)),
                        failed.OrderId.ToString("N"),
                        failed.OccurredOnUtc),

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
