using AegisPay.Notification.Domain;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Notification.Infrastructure.Persistence;

internal sealed class NotificationRepository(NotificationDbContext dbContext) : INotificationRepository
{
    public async Task AddAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        await dbContext.NotificationMessages.AddAsync(message, cancellationToken);
    }

    public Task<NotificationMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.NotificationMessages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationMessage>> GetDeadLetteredAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.NotificationMessages
            .AsNoTracking()
            .Where(m => m.Status == NotificationStatus.DeadLettered)
            .OrderByDescending(m => m.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
