using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Order.Domain;

public sealed class Order : AuditableAggregateRoot
{
    private readonly List<OrderItem> _items = [];

    private Order() { }

    private Order(Guid id, Guid customerId, string currency, IEnumerable<OrderItem> items, DateTime utcNow)
        : base(id)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("ORDER_INVALID_CUSTOMER", "CustomerId cannot be empty.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new DomainException("ORDER_INVALID_CURRENCY", "Currency must be a 3-letter ISO code.");

        var itemList = items.ToList();
        if (itemList.Count == 0)
            throw new DomainException("ORDER_EMPTY_ITEMS", "Order must contain at least one item.");

        CustomerId = customerId;
        Currency = currency.Trim().ToUpperInvariant();
        Status = OrderStatus.Pending;
        _items.AddRange(itemList);
        TotalAmount = _items.Sum(i => i.LineTotal);

        RaiseDomainEvent(new OrderCreatedDomainEvent(
            Guid.NewGuid(),
            utcNow,
            Id,
            CustomerId,
            TotalAmount,
            Currency));
    }

    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public string Currency { get; private set; } = string.Empty;
    public decimal TotalAmount { get; private set; }
    public string? FailureReason { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public string? DeliveryAddress { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public static Order Create(
        Guid customerId,
        string currency,
        IEnumerable<(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity)> items,
        DateTime utcNow)
    {
        var orderItems = items.Select(i =>
            new OrderItem(Guid.NewGuid(), i.ProductId, i.ProductName, i.UnitPrice, i.Quantity));

        return new Order(Guid.NewGuid(), customerId, currency, orderItems, utcNow);
    }

    public static Order CreatePendingPayment(
        Guid customerId,
        string currency,
        IEnumerable<(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity)> items,
        string idempotencyKey,
        string deliveryAddress,
        DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new DomainException("ORDER_IDEMPOTENCY_KEY_REQUIRED", "IdempotencyKey is required.");

        var order = Create(customerId, currency, items, utcNow);
        order.Status = OrderStatus.PendingPayment;
        order.IdempotencyKey = idempotencyKey.Trim();
        order.DeliveryAddress = string.IsNullOrWhiteSpace(deliveryAddress) ? null : deliveryAddress.Trim();
        return order;
    }

    public void MarkInventoryReserved()
    {
        if (Status != OrderStatus.Pending)
            throw new DomainException("ORDER_INVALID_STATE", $"Cannot reserve inventory when order is {Status}.");

        Status = OrderStatus.InventoryReserved;
    }

    public void MarkPaid()
    {
        if (Status != OrderStatus.InventoryReserved)
            throw new DomainException("ORDER_INVALID_STATE", $"Cannot mark order paid when status is {Status}.");

        Status = OrderStatus.Paid;
    }

    public void ReopenForPaymentRetry()
    {
        if (Status != OrderStatus.Failed)
            throw new DomainException("ORDER_INVALID_STATE", $"Cannot reopen order for payment retry from {Status}.");

        Status = OrderStatus.PendingPayment;
        FailureReason = null;
    }

    public void MarkConfirmed(DateTime? utcNow = null)
    {
        if (Status is not (OrderStatus.PendingPayment or OrderStatus.InventoryReserved or OrderStatus.Pending))
            throw new DomainException("ORDER_INVALID_STATE", $"Cannot confirm order when status is {Status}.");

        Status = OrderStatus.Confirmed;
        RaiseDomainEvent(new OrderConfirmedDomainEvent(
            Guid.NewGuid(),
            utcNow ?? DateTime.UtcNow,
            Id,
            CustomerId,
            TotalAmount,
            Currency));
    }

    public Result Cancel(string reason, DateTime utcNow)
    {
        if (Status is OrderStatus.Paid or OrderStatus.Confirmed or OrderStatus.Cancelled or OrderStatus.Failed)
        {
            return Result.Failure(new Error(
                "ORDER_CANNOT_CANCEL",
                $"Order in '{Status}' status cannot be cancelled."));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(new Error("ORDER_CANCEL_REASON_REQUIRED", "Cancellation reason is required."));
        }

        Status = OrderStatus.Cancelled;
        FailureReason = reason.Trim();
        RaiseDomainEvent(new OrderCancelledDomainEvent(Guid.NewGuid(), utcNow, Id, FailureReason));
        return Result.Success();
    }

    public void MarkFailed(string reason)
    {
        if (Status is OrderStatus.Paid or OrderStatus.Confirmed)
            throw new DomainException("ORDER_INVALID_STATE", "Confirmed/Paid order cannot be marked as failed.");

        Status = OrderStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Order processing failed." : reason.Trim();
    }
}
