using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Payment.Application.Abstractions;
using AegisPay.Payment.Domain;
using MediatR;

namespace AegisPay.Payment.Application.Payments.ReconcilePayment;

public sealed record ReconcilePaymentCommand(Guid PaymentId) : IRequest<PaymentResponse>;

public sealed class ReconcilePaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IPaymentGatewayClient gatewayClient,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<ReconcilePaymentCommand, PaymentResponse>
{
    public async Task<PaymentResponse> Handle(ReconcilePaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(PaymentTransaction), request.PaymentId);

        if (payment.Status is PaymentStatus.Succeeded or PaymentStatus.Failed or PaymentStatus.Refunded)
        {
            return PaymentResponse.FromDomain(payment);
        }

        var statusResult = await gatewayClient.GetTransactionStatusAsync(
            payment.OrderId,
            payment.IdempotencyKey,
            cancellationToken);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        if (statusResult.Succeeded && !string.IsNullOrWhiteSpace(statusResult.ProviderReference))
        {
            payment.MarkSucceeded(statusResult.ProviderReference, utcNow);
        }
        else
        {
            payment.MarkFailed(statusResult.FailureReason ?? "Reconciliation confirmed payment failed.", utcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return PaymentResponse.FromDomain(payment);
    }
}
