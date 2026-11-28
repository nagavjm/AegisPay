using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Order.Application.Orders.Saga;
using AegisPay.Order.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Order.Infrastructure.Messaging;

/// <summary>
/// Idempotent Inbox processor for Order Saga integration events.
/// </summary>
public sealed class OrderSagaInboxProcessor(
    OrderDbContext dbContext,
    ISender sender,
    TimeProvider timeProvider)
{
    private const string ConsumerName = "OrderSaga";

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
            return false; // Duplicate delivery safely ignored
        }

        switch (eventType)
        {
            case nameof(InventoryReservedIntegrationEvent):
                var invOk = JsonSerializer.Deserialize<InventoryReservedIntegrationEvent>(payload)!;
                await sender.Send(new HandleInventoryReservedCommand(invOk.OrderId), cancellationToken);
                break;

            case nameof(InventoryReservationFailedIntegrationEvent):
                var invFail = JsonSerializer.Deserialize<InventoryReservationFailedIntegrationEvent>(payload)!;
                await sender.Send(new HandleInventoryFailedCommand(invFail.OrderId, invFail.Reason), cancellationToken);
                break;

            case nameof(PaymentSucceededIntegrationEvent):
                var payOk = JsonSerializer.Deserialize<PaymentSucceededIntegrationEvent>(payload)!;
                await sender.Send(new HandlePaymentSucceededCommand(payOk.OrderId), cancellationToken);
                break;

            case nameof(PaymentFailedIntegrationEvent):
                var payFail = JsonSerializer.Deserialize<PaymentFailedIntegrationEvent>(payload)!;
                await sender.Send(new HandlePaymentFailedCommand(payFail.OrderId, payFail.Reason), cancellationToken);
                break;

            default:
                return false;
        }

        dbContext.InboxMessages.Add(new InboxMessage(messageId, ConsumerName, timeProvider.GetUtcNow().UtcDateTime));
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
