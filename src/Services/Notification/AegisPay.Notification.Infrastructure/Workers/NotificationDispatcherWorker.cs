using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Notification.Application.Abstractions;
using AegisPay.Notification.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AegisPay.Notification.Infrastructure.Workers;

public sealed class NotificationDispatcherWorker(
    INotificationQueue queue,
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<NotificationDispatcherWorker> logger) : BackgroundService
{
    private const int MaxAttempts = 3;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notificationId in queue.DequeueAllAsync(stoppingToken))
        {
            await ProcessWithRetryAsync(notificationId, stoppingToken);
        }
    }

    internal async Task ProcessWithRetryAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var sender = scope.ServiceProvider.GetRequiredService<INotificationSender>();

        var message = await repository.GetByIdAsync(notificationId, cancellationToken);
        if (message is null || message.Status != NotificationStatus.Pending)
        {
            return;
        }

        while (message.Status == NotificationStatus.Pending && !cancellationToken.IsCancellationRequested)
        {
            try
            {
                await sender.SendAsync(message, cancellationToken);
                message.MarkSent(timeProvider.GetUtcNow().UtcDateTime);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.RecordFailure(ex.Message, MaxAttempts);
                logger.LogWarning(
                    ex,
                    "Notification {NotificationId} attempt {Attempt}/{Max} failed.",
                    message.Id,
                    message.AttemptCount,
                    MaxAttempts);

                if (message.Status == NotificationStatus.Pending)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(50 * message.AttemptCount), cancellationToken);
                }
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
