using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Payment.Domain;
using MediatR;

namespace AegisPay.Payment.Application.Payments.GetPaymentById;

public sealed record GetPaymentByIdQuery(Guid PaymentId) : IRequest<PaymentResponse>;

public sealed class GetPaymentByIdQueryHandler(IPaymentRepository paymentRepository)
    : IRequestHandler<GetPaymentByIdQuery, PaymentResponse>
{
    public async Task<PaymentResponse> Handle(GetPaymentByIdQuery request, CancellationToken cancellationToken)
    {
        var payment = await paymentRepository.GetByIdAsync(request.PaymentId, cancellationToken)
            ?? throw new NotFoundException(nameof(PaymentTransaction), request.PaymentId);

        return PaymentResponse.FromDomain(payment);
    }
}
