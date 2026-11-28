using AegisPay.Payment.Domain;

namespace AegisPay.Payment.Application.Payments;

public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    Guid CustomerId,
    decimal Amount,
    string Currency,
    string IdempotencyKey,
    string Status,
    string? ProviderReference,
    string? FailureReason,
    DateTime CreatedAtUtc)
{
    public static PaymentResponse FromDomain(PaymentTransaction payment) => new(
        payment.Id,
        payment.OrderId,
        payment.CustomerId,
        payment.Amount,
        payment.Currency,
        payment.IdempotencyKey,
        payment.Status.ToString(),
        payment.ProviderReference,
        payment.FailureReason,
        payment.CreatedAtUtc);
}
