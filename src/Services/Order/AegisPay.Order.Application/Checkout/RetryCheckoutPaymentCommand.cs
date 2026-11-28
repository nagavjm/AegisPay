using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Application.Abstractions;
using AegisPay.Order.Domain;
using MediatR;

namespace AegisPay.Order.Application.Checkout;

public sealed record RetryCheckoutPaymentCommand(
    Guid OrderId,
    Guid CustomerId,
    string IdempotencyKey) : IRequest<SubmitCheckoutResponse>;

public sealed class RetryCheckoutPaymentCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    ICartServiceClient cartClient,
    IInventoryServiceClient inventoryClient,
    IPaymentServiceClient paymentClient) : IRequestHandler<RetryCheckoutPaymentCommand, SubmitCheckoutResponse>
{
    public async Task<SubmitCheckoutResponse> Handle(
        RetryCheckoutPaymentCommand request,
        CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Order), request.OrderId);

        if (order.CustomerId != request.CustomerId)
        {
            throw new DomainException("ORDER_OWNERSHIP_DENIED", "Order does not belong to the authenticated customer.");
        }

        if (order.Status is OrderStatus.Confirmed or OrderStatus.Paid)
        {
            return new SubmitCheckoutResponse(
                order.Id,
                order.Status.ToString(),
                null,
                "Succeeded",
                null,
                null,
                order.Currency,
                order.TotalAmount);
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new DomainException("ORDER_CANCELLED", "Cancelled order cannot be retried.");
        }

        // If previously failed and inventory was released, re-reserve before retrying payment
        if (order.Status == OrderStatus.Failed)
        {
            foreach (var item in order.Items)
            {
                var reserved = await inventoryClient.ReserveAsync(order.Id, item.ProductId, item.Quantity, cancellationToken);
                if (!reserved)
                {
                    await inventoryClient.ReleaseAsync(order.Id, cancellationToken);
                    throw new DomainException("INVENTORY_UNAVAILABLE", $"Insufficient stock to retry '{item.ProductName}'.");
                }
            }

            order.ReopenForPaymentRetry();
        }

        var payment = await paymentClient.ProcessPaymentAsync(
            order.Id,
            request.CustomerId,
            order.TotalAmount,
            order.Currency,
            request.IdempotencyKey,
            cancellationToken);

        if (string.Equals(payment.Status, "Succeeded", StringComparison.OrdinalIgnoreCase))
        {
            if (order.Status == OrderStatus.Failed)
            {
                // Re-created reservation succeeded; confirm order
                order.MarkConfirmed();
            }
            else
            {
                order.MarkConfirmed();
            }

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

        if (!string.Equals(payment.Status, "UnknownPendingReconciliation", StringComparison.OrdinalIgnoreCase))
        {
            await inventoryClient.ReleaseAsync(order.Id, cancellationToken);
            order.MarkFailed(payment.FailureReason ?? "Payment retry failed.");
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new SubmitCheckoutResponse(
            order.Id,
            order.Status.ToString(),
            payment.PaymentId,
            payment.Status,
            null,
            payment.FailureReason,
            order.Currency,
            order.TotalAmount);
    }
}
