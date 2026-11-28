using AegisPay.BuildingBlocks.Security;
using AegisPay.Order.Application.Checkout;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AegisPay.Order.API.Endpoints;

public sealed record ValidateCheckoutRequest(Guid? CustomerId);
public sealed record SubmitCheckoutRequest(Guid? CustomerId, DeliveryAddressDto DeliveryAddress);
public sealed record RetryPaymentRequest(Guid? CustomerId);

public static class CheckoutEndpoints
{
    public static IEndpointRouteBuilder MapCheckoutEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/checkout").WithTags("Checkout");

        group.MapPost("/validate", async (
            ValidateCheckoutRequest request,
            ICurrentUserService currentUser,
            ISender sender,
            CancellationToken ct) =>
        {
            var customerId = ResolveCustomerId(request.CustomerId, currentUser);
            if (customerId is null) return Results.Unauthorized();

            var result = await sender.Send(new ValidateCheckoutCommand(customerId.Value), ct);
            return Results.Ok(result);
        });

        group.MapPost("/submit", async (
            SubmitCheckoutRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICurrentUserService currentUser,
            ISender sender,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(idempotencyKey))
            {
                return Results.BadRequest(new
                {
                    errorCode = "IDEMPOTENCY_KEY_REQUIRED",
                    message = "Idempotency-Key header is required."
                });
            }

            var customerId = ResolveCustomerId(request.CustomerId, currentUser);
            if (customerId is null) return Results.Unauthorized();

            var response = await sender.Send(
                new SubmitCheckoutCommand(customerId.Value, request.DeliveryAddress, idempotencyKey),
                ct);

            return Results.Ok(response);
        });

        group.MapPost("/{orderId:guid}/retry-payment", async (
            Guid orderId,
            RetryPaymentRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICurrentUserService currentUser,
            ISender sender,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(idempotencyKey))
            {
                return Results.BadRequest(new
                {
                    errorCode = "IDEMPOTENCY_KEY_REQUIRED",
                    message = "Idempotency-Key header is required."
                });
            }

            var customerId = ResolveCustomerId(request.CustomerId, currentUser);
            if (customerId is null) return Results.Unauthorized();

            var response = await sender.Send(
                new RetryCheckoutPaymentCommand(orderId, customerId.Value, idempotencyKey),
                ct);

            return Results.Ok(response);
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
