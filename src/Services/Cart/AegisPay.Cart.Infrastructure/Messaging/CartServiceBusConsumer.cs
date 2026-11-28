using System.Text;
using AegisPay.BuildingBlocks.Contracts;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AegisPay.Cart.Infrastructure.Messaging;

internal sealed class CartServiceBusConsumer(
    ServiceBusClient client,
    IServiceScopeFactory scopeFactory,
    ILogger<CartServiceBusConsumer> logger) : BackgroundService
{
    private ServiceBusProcessor? _processor;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _processor = client.CreateProcessor(ServiceBusTopics.Orders, "cart-sub", new ServiceBusProcessorOptions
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
            var inbox = scope.ServiceProvider.GetRequiredService<CartInboxProcessor>();

            await inbox.ProcessEventAsync(messageId, eventType, payload, args.CancellationToken);
            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Error processing Service Bus message {MessageId} in CartService", args.Message.MessageId);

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
