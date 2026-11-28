using AegisPay.Payment.Application.Payments.GetPaymentById;
using AegisPay.Payment.Application.Payments.ProcessPayment;
using AegisPay.Payment.Application.Payments.ReconcilePayment;
using AegisPay.Payment.Application.Payments.RefundPayment;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AegisPay.Payment.API.Endpoints;

public sealed record ProcessPaymentRequest(Guid OrderId, Guid CustomerId, decimal Amount, string Currency);
public sealed record RefundPaymentRequest(string Reason);

public static class PaymentEndpoints
{
    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/payments").WithTags("Payments");

        group.MapPost("/", async (
            ProcessPaymentRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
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

            var command = new ProcessPaymentCommand(
                request.OrderId,
                request.CustomerId,
                request.Amount,
                request.Currency,
                idempotencyKey);

            var payment = await sender.Send(command, ct);
            return Results.Created($"/payments/{payment.Id}", payment);
        });

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var payment = await sender.Send(new GetPaymentByIdQuery(id), ct);
            return Results.Ok(payment);
        });

        group.MapPost("/{id:guid}/reconcile", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var payment = await sender.Send(new ReconcilePaymentCommand(id), ct);
            return Results.Ok(payment);
        });

        group.MapPost("/{id:guid}/refund", async (Guid id, RefundPaymentRequest request, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new RefundPaymentCommand(id, request.Reason), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : Results.BadRequest(new { errorCode = result.Error.Code, message = result.Error.Message });
        });

        return app;
    }
}
