using System.Text;
using AegisPay.BuildingBlocks.Contracts;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AegisPay.Order.Infrastructure.Messaging;

internal abstract class OrderSagaTopicConsumer(
    ServiceBusClient client,
    IServiceScopeFactory scopeFactory,
    string topicName,
    ILogger logger)
    : ServiceBusConsumerBase(client, topicName, "order-saga-sub", logger)
{
    protected override async Task HandleMessageAsync(ProcessMessageEventArgs args, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(args.Message.MessageId, out var messageId))
        {
            throw new InvalidOperationException($"Invalid MessageId '{args.Message.MessageId}'.");
        }

        var eventType = args.Message.Subject;
        var payload = Encoding.UTF8.GetString(args.Message.Body);

        using var scope = scopeFactory.CreateScope();
        var inbox = scope.ServiceProvider.GetRequiredService<OrderSagaInboxProcessor>();

        await inbox.ProcessEventAsync(messageId, eventType, payload, cancellationToken);
    }
}

internal sealed class OrderInventoryEventsConsumer(
    ServiceBusClient client,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderInventoryEventsConsumer> logger)
    : OrderSagaTopicConsumer(client, scopeFactory, ServiceBusTopics.Inventory, logger);

internal sealed class OrderPaymentEventsConsumer(
    ServiceBusClient client,
    IServiceScopeFactory scopeFactory,
    ILogger<OrderPaymentEventsConsumer> logger)
    : OrderSagaTopicConsumer(client, scopeFactory, ServiceBusTopics.Payments, logger);
