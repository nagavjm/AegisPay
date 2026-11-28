namespace AegisPay.Order.Domain;

public enum OrderStatus
{
    Pending = 0,
    InventoryReserved = 1,
    Paid = 2,
    Cancelled = 3,
    Failed = 4,
    PendingPayment = 5,
    Confirmed = 6
}
