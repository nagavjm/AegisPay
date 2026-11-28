using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Payment.Application.Abstractions;
using AegisPay.Payment.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Payment.Application.Payments.RefundPayment;

public sealed record RefundPaymentCommand(Guid PaymentId, string Reason) : IRequest<Result>;

public sealed class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class RefundPaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IUnitOfWork unitOfWork,
    IPaymentGatewayClient gatewayClient,
    TimeProvider timeProvider) : IRequestHandler<RefundPaymentCommand, Result>
{
    public async Task<Result> Handle(RefundPaymentCommand request, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(PaymentTransaction), request.PaymentId);

        if (payment.Status != PaymentStatus.Succeeded || string.IsNullOrWhiteSpace(payment.ProviderReference))
        {
            return Result.Failure(new Error(
                "PAYMENT_CANNOT_REFUND",
                $"Only succeeded payments can be refunded. Current status: '{payment.Status}'."));
        }

        var gatewayResult = await gatewayClient.RefundAsync(
            payment.ProviderReference,
            payment.Amount,
            payment.Currency,
            cancellationToken);

        if (!gatewayResult.Succeeded)
        {
            return Result.Failure(new Error("GATEWAY_REFUND_FAILED", gatewayResult.FailureReason ?? "Refund failed."));
        }

        var refundResult = payment.Refund(request.Reason, timeProvider.GetUtcNow().UtcDateTime);
        if (refundResult.IsFailure)
        {
            return refundResult;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
