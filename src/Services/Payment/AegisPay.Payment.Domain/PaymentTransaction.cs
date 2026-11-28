using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Payment.Domain;

public sealed class PaymentTransaction : AuditableAggregateRoot
{
    private PaymentTransaction() { }

    private PaymentTransaction(
        Guid id,
        Guid orderId,
        Guid customerId,
        decimal amount,
        string currency,
        string idempotencyKey)
        : base(id)
    {
        if (orderId == Guid.Empty)
            throw new DomainException("PAYMENT_INVALID_ORDER", "OrderId cannot be empty.");
        if (customerId == Guid.Empty)
            throw new DomainException("PAYMENT_INVALID_CUSTOMER", "CustomerId cannot be empty.");
        if (amount <= 0)
            throw new DomainException("PAYMENT_INVALID_AMOUNT", "Amount must be greater than zero.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new DomainException("PAYMENT_INVALID_CURRENCY", "Currency must be a 3-letter ISO code.");
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new DomainException("PAYMENT_IDEMPOTENCY_KEY_REQUIRED", "IdempotencyKey is required.");

        OrderId = orderId;
        CustomerId = customerId;
        Amount = amount;
        Currency = currency.Trim().ToUpperInvariant();
        IdempotencyKey = idempotencyKey.Trim();
        Status = PaymentStatus.Pending;
    }

    public Guid OrderId { get; private set; }
    public Guid CustomerId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public string? ProviderReference { get; private set; }
    public string? FailureReason { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static PaymentTransaction Create(
        Guid orderId,
        Guid customerId,
        decimal amount,
        string currency,
        string idempotencyKey) =>
        new(Guid.NewGuid(), orderId, customerId, amount, currency, idempotencyKey);

    public void MarkSucceeded(string providerReference, DateTime utcNow)
    {
        if (Status is not (PaymentStatus.Pending or PaymentStatus.UnknownPendingReconciliation))
            throw new DomainException("PAYMENT_INVALID_STATE", $"Cannot mark payment succeeded from {Status}.");
        if (string.IsNullOrWhiteSpace(providerReference))
            throw new DomainException("PAYMENT_PROVIDER_REF_REQUIRED", "Provider reference is required.");

        Status = PaymentStatus.Succeeded;
        ProviderReference = providerReference.Trim();
        FailureReason = null;
        RaiseDomainEvent(new PaymentSucceededDomainEvent(
            Guid.NewGuid(), utcNow, Id, OrderId, Amount, Currency, ProviderReference));
    }

    public void MarkFailed(string reason, DateTime utcNow)
    {
        if (Status is not (PaymentStatus.Pending or PaymentStatus.UnknownPendingReconciliation))
            throw new DomainException("PAYMENT_INVALID_STATE", $"Cannot mark payment failed from {Status}.");

        Status = PaymentStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Payment declined." : reason.Trim();
        RaiseDomainEvent(new PaymentFailedDomainEvent(Guid.NewGuid(), utcNow, Id, OrderId, FailureReason));
    }

    public void MarkPendingReconciliation(string reason)
    {
        if (Status != PaymentStatus.Pending)
            throw new DomainException("PAYMENT_INVALID_STATE", $"Cannot mark payment pending reconciliation from {Status}.");

        Status = PaymentStatus.UnknownPendingReconciliation;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Provider timeout; pending status reconciliation." : reason.Trim();
    }

    public Result Refund(string reason, DateTime utcNow)
    {
        if (Status != PaymentStatus.Succeeded)
        {
            return Result.Failure(new Error(
                "PAYMENT_CANNOT_REFUND",
                $"Only succeeded payments can be refunded. Current status: '{Status}'."));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(new Error("PAYMENT_REFUND_REASON_REQUIRED", "Refund reason is required."));
        }

        Status = PaymentStatus.Refunded;
        FailureReason = reason.Trim();
        RaiseDomainEvent(new PaymentRefundedDomainEvent(Guid.NewGuid(), utcNow, Id, OrderId, Amount, FailureReason));
        return Result.Success();
    }
}
