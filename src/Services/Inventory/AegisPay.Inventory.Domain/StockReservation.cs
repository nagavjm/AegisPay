using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Inventory.Domain;

public enum ReservationStatus
{
    Reserved = 0,
    Released = 1,
    Committed = 2
}

public sealed class StockReservation : Entity
{
    private StockReservation() { }

    internal StockReservation(Guid id, Guid orderId, Guid productId, int quantity, DateTime utcNow)
        : base(id)
    {
        if (orderId == Guid.Empty)
            throw new DomainException("RESERVATION_INVALID_ORDER", "OrderId cannot be empty.");
        if (productId == Guid.Empty)
            throw new DomainException("RESERVATION_INVALID_PRODUCT", "ProductId cannot be empty.");
        if (quantity <= 0)
            throw new DomainException("RESERVATION_INVALID_QUANTITY", "Quantity must be greater than zero.");

        OrderId = orderId;
        ProductId = productId;
        Quantity = quantity;
        Status = ReservationStatus.Reserved;
        CreatedAtUtc = utcNow;
    }

    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public Result Release()
    {
        if (Status != ReservationStatus.Reserved)
        {
            return Result.Failure(new Error(
                "RESERVATION_NOT_RESERVED",
                $"Cannot release reservation in '{Status}' status."));
        }

        Status = ReservationStatus.Released;
        return Result.Success();
    }
}
