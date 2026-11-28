using AegisPay.BuildingBlocks.Security;
using AegisPay.Cart.Application.Carts.AddCartItem;
using AegisPay.Cart.Application.Carts.ClearCart;
using AegisPay.Cart.Application.Carts.GetCart;
using AegisPay.Cart.Application.Carts.RemoveCartItem;
using AegisPay.Cart.Application.Carts.UpdateCartItemQuantity;
using MediatR;

namespace AegisPay.Cart.API.Endpoints;

public sealed record AddCartItemRequest(Guid ProductId, int Quantity, Guid? CustomerId = null);
public sealed record UpdateCartQuantityRequest(int Quantity, Guid? CustomerId = null);

public static class CartEndpoints
{
    public static IEndpointRouteBuilder MapCartEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/cart").WithTags("Cart");

        group.MapGet("/", async (
            Guid? customerId,
            ICurrentUserService currentUser,
            ISender sender,
            CancellationToken ct) =>
        {
            var resolvedId = ResolveCustomerId(customerId, currentUser);
            if (resolvedId is null)
            {
                return Results.Unauthorized();
            }

            var cart = await sender.Send(new GetCartQuery(resolvedId.Value), ct);
            return Results.Ok(cart);
        });

        group.MapPost("/items", async (
            AddCartItemRequest request,
            ICurrentUserService currentUser,
            ISender sender,
            CancellationToken ct) =>
        {
            var resolvedId = ResolveCustomerId(request.CustomerId, currentUser);
            if (resolvedId is null)
            {
                return Results.Unauthorized();
            }

            var cart = await sender.Send(new AddCartItemCommand(resolvedId.Value, request.ProductId, request.Quantity), ct);
            return Results.Ok(cart);
        });

        group.MapPut("/items/{productId:guid}", async (
            Guid productId,
            UpdateCartQuantityRequest request,
            ICurrentUserService currentUser,
            ISender sender,
            CancellationToken ct) =>
        {
            var resolvedId = ResolveCustomerId(request.CustomerId, currentUser);
            if (resolvedId is null)
            {
                return Results.Unauthorized();
            }

            var cart = await sender.Send(new UpdateCartItemQuantityCommand(resolvedId.Value, productId, request.Quantity), ct);
            return Results.Ok(cart);
        });

        group.MapDelete("/items/{productId:guid}", async (
            Guid productId,
            Guid? customerId,
            ICurrentUserService currentUser,
            ISender sender,
            CancellationToken ct) =>
        {
            var resolvedId = ResolveCustomerId(customerId, currentUser);
            if (resolvedId is null)
            {
                return Results.Unauthorized();
            }

            var cart = await sender.Send(new RemoveCartItemCommand(resolvedId.Value, productId), ct);
            return Results.Ok(cart);
        });

        group.MapDelete("/", async (
            Guid? customerId,
            ICurrentUserService currentUser,
            ISender sender,
            CancellationToken ct) =>
        {
            var resolvedId = ResolveCustomerId(customerId, currentUser);
            if (resolvedId is null)
            {
                return Results.Unauthorized();
            }

            await sender.Send(new ClearCartCommand(resolvedId.Value), ct);
            return Results.NoContent();
        });

        return app;
    }

    private static Guid? ResolveCustomerId(Guid? requestedCustomerId, ICurrentUserService currentUser)
    {
        if (currentUser.IsAuthenticated && Guid.TryParse(currentUser.UserId, out var authCustomerId))
        {
            if (requestedCustomerId.HasValue && requestedCustomerId.Value != authCustomerId)
            {
                return null;
            }

            return authCustomerId;
        }

        return requestedCustomerId;
    }
}
