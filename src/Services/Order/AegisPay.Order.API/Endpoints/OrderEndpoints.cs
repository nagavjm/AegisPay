using AegisPay.Order.Application.Orders.CancelOrder;
using AegisPay.Order.Application.Orders.CreateOrder;
using AegisPay.Order.Application.Orders.GetOrderById;
using MediatR;

namespace AegisPay.Order.API.Endpoints;

public sealed record CancelOrderRequest(string Reason);

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders").WithTags("Orders");

        group.MapPost("/", async (CreateOrderCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return Results.Created($"/orders/{created.Id}", created);
        });

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var order = await sender.Send(new GetOrderByIdQuery(id), ct);
            return Results.Ok(order);
        });

        group.MapPost("/{id:guid}/cancel", async (Guid id, CancelOrderRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new CancelOrderCommand(id, request.Reason), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.BadRequest(new { errorCode = result.Error.Code, message = result.Error.Message });
        });

        return app;
    }
}
