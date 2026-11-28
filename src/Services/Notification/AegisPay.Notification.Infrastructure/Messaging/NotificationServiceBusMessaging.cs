using System.Text;
using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Notification.Application.Notifications.SendNotification;
using AegisPay.Notification.Domain;
using AegisPay.Notification.Infrastructure.Persistence;
using Azure.Messaging.ServiceBus;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AegisPay.Notification.Infrastructure.Messaging;

public sealed class NotificationInboxProcessor(
    NotificationDbContext dbContext,
    ISender sender,
    TimeProvider timeProvider)
{
    private const string ConsumerName = "NotificationService";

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
            case nameof(PaymentSucceededIntegrationEvent):
                var succeeded = JsonSerializer.Deserialize<PaymentSucceededIntegrationEvent>(payload)!;
                await sender.Send(new SendNotificationCommand(
                    $"order-{succeeded.OrderId:N}@aegispay.local",
                    NotificationChannel.Email,
                    $"Payment Confirmed for Order {succeeded.OrderId}",
                    $"Your payment {succeeded.PaymentId} of {succeeded.Amount} {succeeded.Currency} succeeded."),
                    cancellationToken);
                break;

            case nameof(PaymentFailedIntegrationEvent):
                var failed = JsonSerializer.Deserialize<PaymentFailedIntegrationEvent>(payload)!;
                await sender.Send(new SendNotificationCommand(
                    $"order-{failed.OrderId:N}@aegispay.local",
                    NotificationChannel.Email,
                    $"Payment Failed for Order {failed.OrderId}",
                    $"Your payment failed: {failed.Reason}"),
                    cancellationToken);
                break;

            default:
                return false;
        }

        dbContext.InboxMessages.Add(new InboxMessage(messageId, ConsumerName, timeProvider.GetUtcNow().UtcDateTime));
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}

internal sealed class NotificationServiceBusConsumer(
    ServiceBusClient client,
    IServiceScopeFactory scopeFactory,
    ILogger<NotificationServiceBusConsumer> logger) : BackgroundService
{
    private ServiceBusProcessor? _processor;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = client.CreateProcessor(ServiceBusTopics.Payments, "notification-sub", new ServiceBusProcessorOptions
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
            var inbox = scope.ServiceProvider.GetRequiredService<NotificationInboxProcessor>();

            await inbox.ProcessEventAsync(messageId, eventType, payload, args.CancellationToken);
            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Error processing Service Bus message {MessageId} in NotificationService", args.Message.MessageId);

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
