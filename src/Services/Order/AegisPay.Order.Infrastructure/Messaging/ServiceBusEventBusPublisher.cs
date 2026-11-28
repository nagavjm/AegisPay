using System.Collections.Concurrent;
using System.Text;
using AegisPay.BuildingBlocks.Contracts;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;

namespace AegisPay.Order.Infrastructure.Messaging;

internal sealed class ServiceBusEventBusPublisher(
    ServiceBusClient client,
    ILogger<ServiceBusEventBusPublisher> logger) : IEventBusPublisher, IAsyncDisposable
{
    private readonly ConcurrentDictionary<string, ServiceBusSender> _senders = new();

    public async Task PublishAsync(
        string topic,
        string eventType,
        string payload,
        Guid messageId,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        var sender = _senders.GetOrAdd(topic, t => client.CreateSender(t));

        var message = new ServiceBusMessage(Encoding.UTF8.GetBytes(payload))
        {
            MessageId = messageId.ToString(),
            CorrelationId = correlationId,
            Subject = eventType,
            ContentType = "application/json"
        };

        await sender.SendMessageAsync(message, cancellationToken);
        logger.LogInformation("Published {EventType} ({MessageId}) to topic {Topic}", eventType, messageId, topic);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var sender in _senders.Values)
        {
            await sender.DisposeAsync();
        }
    }
}

internal sealed class NoOpEventBusPublisher(ILogger<NoOpEventBusPublisher> logger) : IEventBusPublisher
{
    public Task PublishAsync(
        string topic,
        string eventType,
        string payload,
        Guid messageId,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "ServiceBus not configured; skipped publish of {EventType} ({MessageId}) to {Topic}",
            eventType,
            messageId,
            topic);
        return Task.CompletedTask;
    }
}
