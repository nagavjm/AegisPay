using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Payment.Application.Payments.ProcessPayment;
using AegisPay.Payment.Infrastructure.Persistence;
using Azure.Messaging.ServiceBus;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AegisPay.Payment.Infrastructure.Messaging;

internal sealed class PaymentServiceBusEventBusPublisher(
    ServiceBusClient client,
    ILogger<PaymentServiceBusEventBusPublisher> logger) : IEventBusPublisher, IAsyncDisposable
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

internal sealed class NoOpPaymentEventBusPublisher(ILogger<NoOpPaymentEventBusPublisher> logger) : IEventBusPublisher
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

internal sealed class PaymentOutboxPublisherWorker(
    IServiceScopeFactory scopeFactory,
    IEventBusPublisher publisher,
    TimeProvider timeProvider,
    ILogger<PaymentOutboxPublisherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishPendingBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "PaymentOutboxPublisherWorker batch failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task PublishPendingBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();

        var pending = await dbContext.OutboxMessages
            .Where(m => m.ProcessedOnUtc == null && m.RetryCount < 5)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var msg in pending)
        {
            try
            {
                await publisher.PublishAsync(
                    msg.Topic,
                    msg.EventType,
                    msg.Payload,
                    msg.Id,
                    msg.CorrelationId,
                    cancellationToken);

                msg.MarkProcessed(timeProvider.GetUtcNow().UtcDateTime);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                msg.MarkFailed(ex.Message);
                logger.LogWarning(ex, "Failed to publish Payment OutboxMessage {OutboxId}", msg.Id);
            }
        }

        if (pending.Count > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}

public sealed class PaymentInboxProcessor(
    PaymentDbContext dbContext,
    ISender sender,
    TimeProvider timeProvider)
{
    private const string ConsumerName = "PaymentService";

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
            case nameof(InventoryReservedIntegrationEvent):
                var reserved = JsonSerializer.Deserialize<InventoryReservedIntegrationEvent>(payload)!;
                await sender.Send(new ProcessPaymentCommand(
                    reserved.OrderId,
                    reserved.CustomerId,
                    reserved.TotalAmount,
                    reserved.Currency,
                    $"order-{reserved.OrderId:N}"), cancellationToken);
                break;

            default:
                return false;
        }

        dbContext.InboxMessages.Add(new InboxMessage(messageId, ConsumerName, timeProvider.GetUtcNow().UtcDateTime));
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}

internal sealed class PaymentServiceBusConsumer(
    ServiceBusClient client,
    IServiceScopeFactory scopeFactory,
    ILogger<PaymentServiceBusConsumer> logger) : BackgroundService
{
    private ServiceBusProcessor? _processor;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = client.CreateProcessor(ServiceBusTopics.Inventory, "payment-sub", new ServiceBusProcessorOptions
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = 4,
            PrefetchCount = 10
        });

        _processor.ProcessMessageAsync += OnMessageAsync;
        _processor.ProcessErrorAsync += OnErrorAsync;

        await _processor.StartProcessingAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Graceful shutdown
        }
    }

    private async Task OnMessageAsync(ProcessMessageEventArgs args)
    {
        try
        {
            if (!Guid.TryParse(args.Message.MessageId, out var messageId))
            {
                throw new InvalidOperationException($"Invalid MessageId '{args.Message.MessageId}'.");
            }

            var eventType = args.Message.Subject;
            var payload = Encoding.UTF8.GetString(args.Message.Body);

            using var scope = scopeFactory.CreateScope();
            var inbox = scope.ServiceProvider.GetRequiredService<PaymentInboxProcessor>();

            await inbox.ProcessEventAsync(messageId, eventType, payload, args.CancellationToken);
            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Error processing Service Bus message {MessageId} in PaymentService", args.Message.MessageId);

            if (args.Message.DeliveryCount >= 3)
            {
                await args.DeadLetterMessageAsync(
                    args.Message,
                    "MaxDeliveryAttemptsExceeded",
                    ex.Message,
                    args.CancellationToken);
            }
            else
            {
                await args.AbandonMessageAsync(args.Message, cancellationToken: args.CancellationToken);
            }
        }
    }

    private Task OnErrorAsync(ProcessErrorEventArgs args)
    {
        logger.LogError(args.Exception, "Service Bus processor error on {EntityPath} ({Source})", args.EntityPath, args.ErrorSource);
        return Task.CompletedTask;
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            await _processor.DisposeAsync();
        }

        await base.StopAsync(cancellationToken);
    }
}
