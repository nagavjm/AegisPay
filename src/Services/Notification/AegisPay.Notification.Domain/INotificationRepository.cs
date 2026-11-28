namespace AegisPay.Notification.Domain;

public interface INotificationRepository
{
    Task AddAsync(NotificationMessage message, CancellationToken cancellationToken = default);
    Task<NotificationMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<NotificationMessage>> GetDeadLetteredAsync(CancellationToken cancellationToken = default);
}
