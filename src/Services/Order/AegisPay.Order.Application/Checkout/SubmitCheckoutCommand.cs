using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Application.Abstractions;
using AegisPay.Order.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Order.Application.Checkout;

public sealed record SubmitCheckoutCommand(
    Guid CustomerId,
    DeliveryAddressDto DeliveryAddress,
    string IdempotencyKey) : IRequest<SubmitCheckoutResponse>;

public sealed class SubmitCheckoutCommandValidator : AbstractValidator<SubmitCheckoutCommand>
{
    public SubmitCheckoutCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.DeliveryAddress).NotNull();
        RuleFor(x => x.DeliveryAddress.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.DeliveryAddress.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.DeliveryAddress.Street).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DeliveryAddress.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DeliveryAddress.Country).NotEmpty().MaximumLength(100);
    }
}

public sealed class SubmitCheckoutCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    ICartServiceClient cartClient,
    IProductCatalogClient productClient,
    IInventoryServiceClient inventoryClient,
    IPaymentServiceClient paymentClient,
    TimeProvider timeProvider) : IRequestHandler<SubmitCheckoutCommand, SubmitCheckoutResponse>
{
    public async Task<SubmitCheckoutResponse> Handle(SubmitCheckoutCommand request, CancellationToken cancellationToken)
    {
        // 1. Idempotency check: prevent duplicate order & payment on repeated submit
        var existingOrder = await orderRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);
        if (existingOrder is not null)
        {
            return new SubmitCheckoutResponse(
                existingOrder.Id,
                existingOrder.Status.ToString(),
                null,
                existingOrder.Status == OrderStatus.Confirmed ? "Succeeded" : existingOrder.Status.ToString(),
                null,
                existingOrder.FailureReason,
                existingOrder.Currency,
                existingOrder.TotalAmount);
        }

        // 2. Authoritative backend validation (never trust frontend amounts)
        var validation = await CheckoutValidator.ValidateAsync(
            request.CustomerId,
            cartClient,
            productClient,
            inventoryClient,
            timeProvider,
            cancellationToken);

        if (!validation.IsValid || validation.Items.Count == 0)
        {
            throw new DomainException(
                "CHECKOUT_VALIDATION_FAILED",
                string.Join("; ", validation.ValidationErrors));
        }

        // 3. Create durable Order in PendingPayment BEFORE reserving stock & initiating payment
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var order = Domain.Order.CreatePendingPayment(
            request.CustomerId,
            validation.Currency,
            validation.Items.Select(i => (i.ProductId, i.ProductName, i.UnitPrice, i.Quantity)),
            request.IdempotencyKey,
            request.DeliveryAddress.ToFormattedString(),
            utcNow);

        await orderRepository.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // 4. Reserve inventory for all items
        var anyReserved = false;
        foreach (var item in validation.Items)
        {
            var reserved = await inventoryClient.ReserveAsync(order.Id, item.ProductId, item.Quantity, cancellationToken);
            if (!reserved)
            {
                if (anyReserved)
                {
                    await inventoryClient.ReleaseAsync(order.Id, cancellationToken);
                }

                order.MarkFailed($"Insufficient inventory for '{item.ProductName}'.");
                await unitOfWork.SaveChangesAsync(cancellationToken);

                return new SubmitCheckoutResponse(
                    order.Id,
                    order.Status.ToString(),
                    null,
                    "NotAttempted",
                    null,
                    order.FailureReason,
                    order.Currency,
                    order.TotalAmount);
            }

            anyReserved = true;
        }

        // 5. Initiate Payment with Idempotency-Key
        var payment = await paymentClient.ProcessPaymentAsync(
            order.Id,
            request.CustomerId,
            order.TotalAmount,
            order.Currency,
            request.IdempotencyKey,
            cancellationToken);

        if (string.Equals(payment.Status, "Succeeded", StringComparison.OrdinalIgnoreCase))
        {
            order.MarkConfirmed();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await cartClient.ClearCartAsync(request.CustomerId, cancellationToken);

            return new SubmitCheckoutResponse(
                order.Id,
                order.Status.ToString(),
                payment.PaymentId,
                payment.Status,
                payment.ProviderReference,
                null,
                order.Currency,
                order.TotalAmount);
        }

        if (string.Equals(payment.Status, "UnknownPendingReconciliation", StringComparison.OrdinalIgnoreCase))
        {
            // Timeout occurred: keep PendingPayment & reserved stock until reconciled
            return new SubmitCheckoutResponse(
                order.Id,
                order.Status.ToString(),
                payment.PaymentId,
                payment.Status,
                null,
                payment.FailureReason ?? "Payment timed out; awaiting provider reconciliation.",
                order.Currency,
                order.TotalAmount);
        }

        // Confirmed payment failure: release reserved stock and mark order failed
        await inventoryClient.ReleaseAsync(order.Id, cancellationToken);
        order.MarkFailed(payment.FailureReason ?? "Payment failed.");
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new SubmitCheckoutResponse(
            order.Id,
            order.Status.ToString(),
            payment.PaymentId,
            payment.Status,
            null,
            order.FailureReason,
            order.Currency,
            order.TotalAmount);
    }
}
