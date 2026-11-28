using AegisPay.Inventory.Application.Products.CreateProductStock;
using AegisPay.Inventory.Application.Products.GetProductStock;
using AegisPay.Inventory.Application.Products.RestockProduct;
using AegisPay.Inventory.Application.Reservations.ReleaseInventory;
using AegisPay.Inventory.Application.Reservations.ReserveInventory;
using MediatR;

namespace AegisPay.Inventory.API.Endpoints;

public sealed record RestockProductRequest(int Quantity, string? Sku = null, string? Name = null, decimal? UnitPrice = null);

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/inventory").WithTags("Inventory");

        group.MapPost("/products", async (CreateProductStockCommand command, ISender sender, CancellationToken ct) =>
        {
            var created = await sender.Send(command, ct);
            return Results.Created($"/inventory/products/{created.Id}", created);
        });

        group.MapGet("/products/{productId:guid}", async (Guid productId, ISender sender, CancellationToken ct) =>
        {
            var product = await sender.Send(new GetProductStockQuery(productId), ct);
            return Results.Ok(product);
        });

        group.MapPost("/products/{productId:guid}/restock", async (
            Guid productId,
            RestockProductRequest request,
            ISender sender,
            CancellationToken ct) =>
        {
            var updated = await sender.Send(
                new RestockProductCommand(productId, request.Quantity, request.Sku, request.Name, request.UnitPrice),
                ct);
            return Results.Ok(updated);
        });

        group.MapPost("/reservations", async (ReserveInventoryCommand command, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(command, ct);
            return result.IsSuccess
                ? Results.Created($"/inventory/reservations/{result.Value}", new { reservationId = result.Value })
                : Results.Conflict(new { errorCode = result.Error.Code, message = result.Error.Message });
        });

        group.MapPost("/reservations/{orderId:guid}/release", async (Guid orderId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new ReleaseInventoryCommand(orderId), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.BadRequest(new { errorCode = result.Error.Code, message = result.Error.Message });
        });

        return app;
    }
}
