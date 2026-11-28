namespace AegisPay.Payment.Domain;

public interface IPaymentRepository
{
    Task AddAsync(PaymentTransaction payment, CancellationToken cancellationToken = default);
    Task<PaymentTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
}
