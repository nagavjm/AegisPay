using AegisPay.Notification.Application.Abstractions;
using AegisPay.Notification.Domain;
using Microsoft.Extensions.Logging;

namespace AegisPay.Notification.Infrastructure.Workers;

internal sealed class SimulatedNotificationSender(
    ILogger<SimulatedNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        if (message.Recipient.Contains("fail", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Simulated {message.Channel} delivery failure for '{message.Recipient}'.");
        }

        logger.LogInformation(
            "Simulated {Channel} sent to {Recipient} | Subject={Subject}",
            message.Channel,
            message.Recipient,
            message.Subject);

        return Task.CompletedTask;
    }
}
