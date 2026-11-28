using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Notification.Application;
using AegisPay.Notification.Application.Abstractions;
using AegisPay.Notification.Application.Notifications.SendNotification;
using AegisPay.Notification.Domain;
using AegisPay.Notification.Infrastructure.Workers;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AegisPay.UnitTests;

public sealed class NotificationTests
{
    private sealed class InMemoryNotificationRepository : INotificationRepository
    {
        private readonly Dictionary<Guid, NotificationMessage> _store = [];

        public Task AddAsync(NotificationMessage message, CancellationToken cancellationToken = default)
        {
            _store[message.Id] = message;
            return Task.CompletedTask;
        }

        public Task<NotificationMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.GetValueOrDefault(id));

        public Task<IReadOnlyList<NotificationMessage>> GetDeadLetteredAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<NotificationMessage>>(
                _store.Values.Where(m => m.Status == NotificationStatus.DeadLettered).ToList());
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    [Fact]
    public async Task DispatcherWorker_MarksSentOnSuccess_AndDeadLettersAfterMaxRetries()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<INotificationRepository, InMemoryNotificationRepository>();
        services.AddSingleton<IUnitOfWork, FakeUnitOfWork>();
        services.AddSingleton<INotificationQueue, InMemoryNotificationQueue>();
        services.AddSingleton<INotificationSender, SimulatedNotificationSender>();
        services.AddNotificationApplication();

        using var sp = services.BuildServiceProvider();
        var sender = sp.GetRequiredService<ISender>();
        var repo = sp.GetRequiredService<INotificationRepository>();

        var okId = await sender.Send(new SendNotificationCommand(
            "user@example.com", NotificationChannel.Email, "Order Confirmed", "Your order is confirmed."));

        var failId = await sender.Send(new SendNotificationCommand(
            "fail@example.com", NotificationChannel.Sms, "Order Failed", "Payment declined."));

        var worker = new NotificationDispatcherWorker(
            sp.GetRequiredService<INotificationQueue>(),
            sp.GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System,
            NullLogger<NotificationDispatcherWorker>.Instance);

        await worker.ProcessWithRetryAsync(okId, CancellationToken.None);
        await worker.ProcessWithRetryAsync(failId, CancellationToken.None);

        var okMsg = await repo.GetByIdAsync(okId);
        var failMsg = await repo.GetByIdAsync(failId);

        Assert.Equal(NotificationStatus.Sent, okMsg!.Status);
        Assert.Equal(1, okMsg.AttemptCount);

        Assert.Equal(NotificationStatus.DeadLettered, failMsg!.Status);
        Assert.Equal(3, failMsg.AttemptCount);
        Assert.NotEmpty(await repo.GetDeadLetteredAsync());
    }
}
