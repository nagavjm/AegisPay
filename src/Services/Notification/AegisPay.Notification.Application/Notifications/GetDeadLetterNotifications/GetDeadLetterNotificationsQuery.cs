using AegisPay.Notification.Domain;
using MediatR;

namespace AegisPay.Notification.Application.Notifications.GetDeadLetterNotifications;

public sealed record DeadLetterNotificationDto(
    Guid Id,
    string Recipient,
    string Channel,
    string Subject,
    int AttemptCount,
    string? LastError);

public sealed record GetDeadLetterNotificationsQuery : IRequest<IReadOnlyList<DeadLetterNotificationDto>>;

public sealed class GetDeadLetterNotificationsQueryHandler(INotificationRepository repository)
    : IRequestHandler<GetDeadLetterNotificationsQuery, IReadOnlyList<DeadLetterNotificationDto>>
{
    public async Task<IReadOnlyList<DeadLetterNotificationDto>> Handle(
        GetDeadLetterNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var items = await repository.GetDeadLetteredAsync(cancellationToken);
        return items.Select(m => new DeadLetterNotificationDto(
            m.Id,
            m.Recipient,
            m.Channel.ToString(),
            m.Subject,
            m.AttemptCount,
            m.LastError)).ToList();
    }
}
