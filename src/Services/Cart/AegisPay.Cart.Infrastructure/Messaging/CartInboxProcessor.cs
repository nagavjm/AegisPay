using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Cart.Application.Carts.ClearCart;
using AegisPay.Cart.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Cart.Infrastructure.Messaging;

/// <summary>
/// Idempotent Inbox processor for Cart Service integration events (e.g., OrderConfirmed -> ClearCart).
/// </summary>
public sealed class CartInboxProcessor(
    CartDbContext dbContext,
    ISender sender,
    TimeProvider timeProvider)
{
    private const string ConsumerName = "CartService";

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
            case nameof(OrderConfirmedIntegrationEvent):
                var confirmed = JsonSerializer.Deserialize<OrderConfirmedIntegrationEvent>(payload)!;
                await sender.Send(new ClearCartCommand(confirmed.CustomerId), cancellationToken);
                break;

            default:
                return false;
        }

        dbContext.InboxMessages.Add(new InboxMessage(messageId, ConsumerName, timeProvider.GetUtcNow().UtcDateTime));
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
