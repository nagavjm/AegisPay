using System.Threading.Channels;
using AegisPay.Notification.Application.Abstractions;

namespace AegisPay.Notification.Infrastructure.Workers;

internal sealed class InMemoryNotificationQueue : INotificationQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(new BoundedChannelOptions(1000)
    {
        FullMode = BoundedChannelFullMode.Wait
    });

    public ValueTask EnqueueAsync(Guid notificationId, CancellationToken cancellationToken = default) =>
        _channel.Writer.WriteAsync(notificationId, cancellationToken);

    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
