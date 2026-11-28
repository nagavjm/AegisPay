namespace AegisPay.Payment.Domain;

public enum PaymentStatus
{
    Pending = 0,
    Succeeded = 1,
    Failed = 2,
    Refunded = 3,
    UnknownPendingReconciliation = 4
}
