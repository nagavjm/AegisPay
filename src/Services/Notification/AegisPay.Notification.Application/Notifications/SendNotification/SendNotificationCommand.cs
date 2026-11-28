using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Notification.Application.Abstractions;
using AegisPay.Notification.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Notification.Application.Notifications.SendNotification;

public sealed record SendNotificationCommand(
    string Recipient,
    NotificationChannel Channel,
    string Subject,
    string Body) : IRequest<Guid>;

public sealed class SendNotificationCommandValidator : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.Recipient).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(4000);
    }
}

public sealed class SendNotificationCommandHandler(
    INotificationRepository repository,
    IUnitOfWork unitOfWork,
    INotificationQueue queue) : IRequestHandler<SendNotificationCommand, Guid>
{
    public async Task<Guid> Handle(SendNotificationCommand request, CancellationToken cancellationToken)
    {
        var message = NotificationMessage.Create(
            request.Recipient,
            request.Channel,
            request.Subject,
            request.Body);

        await repository.AddAsync(message, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await queue.EnqueueAsync(message.Id, cancellationToken);

        return message.Id;
    }
}
