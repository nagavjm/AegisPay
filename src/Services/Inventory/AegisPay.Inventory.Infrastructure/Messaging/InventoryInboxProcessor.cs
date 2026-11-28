using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Inventory.Application.Reservations.ReleaseInventory;
using AegisPay.Inventory.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Inventory.Infrastructure.Messaging;

/// <summary>
/// Idempotent Inbox processor for Inventory compensation events (PaymentFailed / OrderCancelled -> ReleaseInventory).
/// </summary>
public sealed class InventoryInboxProcessor(
    InventoryDbContext dbContext,
    ISender sender,
    TimeProvider timeProvider)
{
    private const string ConsumerName = "InventoryService";

    public async Task<bool> ProcessEventAsync(
        Guid messageId,
        string eventType,
        string payload,
        CancellationToken cancellationToken = default)
    {
        var alreadyProcessed = await dbContext.InboxMessages
            .AnyAsync(m => m.MessageId == messageId && m.Consumer == ConsumerName, cancellationToken);

        if (alreadyProcessed)
        {
            return false;
        }

        switch (eventType)
        {
            case nameof(PaymentFailedIntegrationEvent):
                var payFailed = JsonSerializer.Deserialize<PaymentFailedIntegrationEvent>(payload)!;
                await sender.Send(new ReleaseInventoryCommand(payFailed.OrderId), cancellationToken);
                break;

            case nameof(OrderCancelledIntegrationEvent):
                var cancelled = JsonSerializer.Deserialize<OrderCancelledIntegrationEvent>(payload)!;
                await sender.Send(new ReleaseInventoryCommand(cancelled.OrderId), cancellationToken);
                break;

            default:
                return false;
        }

        dbContext.InboxMessages.Add(new InboxMessage(messageId, ConsumerName, timeProvider.GetUtcNow().UtcDateTime));
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
