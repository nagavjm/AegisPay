using AegisPay.Notification.Application.Notifications.GetDeadLetterNotifications;
using AegisPay.Notification.Application.Notifications.SendNotification;
using MediatR;

namespace AegisPay.Notification.API.Endpoints;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/notifications").WithTags("Notifications");

        group.MapPost("/", async (SendNotificationCommand command, ISender sender, CancellationToken ct) =>
        {
            var id = await sender.Send(command, ct);
            return Results.Accepted($"/notifications/{id}", new { notificationId = id });
        });

        group.MapGet("/dead-letter", async (ISender sender, CancellationToken ct) =>
        {
            var items = await sender.Send(new GetDeadLetterNotificationsQuery(), ct);
            return Results.Ok(items);
        });

        return app;
    }
}
