using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Payment.Application.Abstractions;
using AegisPay.Payment.Domain;
using FluentValidation;
using MediatR;

namespace AegisPay.Payment.Application.Payments.ProcessPayment;

public sealed record ProcessPaymentCommand(
    Guid OrderId,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    string IdempotencyKey) : IRequest<PaymentResponse>;

public sealed class ProcessPaymentCommandValidator : AbstractValidator<ProcessPaymentCommand>
{
    public ProcessPaymentCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Currency).NotEmpty().Length(3);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ProcessPaymentCommandHandler(
    IPaymentRepository paymentRepository,
    IUnitOfWork unitOfWork,
    IPaymentGatewayClient gatewayClient,
    TimeProvider timeProvider) : IRequestHandler<ProcessPaymentCommand, PaymentResponse>
{
    public async Task<PaymentResponse> Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
    {
        var existing = await paymentRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return PaymentResponse.FromDomain(existing);
        }

        var payment = PaymentTransaction.Create(
            request.OrderId,
            request.CustomerId,
            request.Amount,
            request.Currency,
            request.IdempotencyKey);

        await paymentRepository.AddAsync(payment, cancellationToken);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        try
        {
            var gatewayResult = await gatewayClient.ChargeAsync(
                request.OrderId,
                request.Amount,
                request.Currency,
                request.IdempotencyKey,
                cancellationToken);

            if (gatewayResult.Succeeded && !string.IsNullOrWhiteSpace(gatewayResult.ProviderReference))
            {
                payment.MarkSucceeded(gatewayResult.ProviderReference, utcNow);
            }
            else
            {
                payment.MarkFailed(gatewayResult.FailureReason ?? "Gateway charge failed.", utcNow);
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutException)
        {
            // Never assume a timeout means failure; mark for reconciliation before any retry.
            payment.MarkPendingReconciliation("Payment provider timed out; reconciliation required.");
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return PaymentResponse.FromDomain(payment);
    }
}
