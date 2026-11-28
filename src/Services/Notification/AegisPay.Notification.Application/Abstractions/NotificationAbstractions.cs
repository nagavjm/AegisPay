using AegisPay.Notification.Domain;

namespace AegisPay.Notification.Application.Abstractions;

public interface INotificationSender
{
    Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default);
}

public interface INotificationQueue
{
    ValueTask EnqueueAsync(Guid notificationId, CancellationToken cancellationToken = default);
    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken);
}
