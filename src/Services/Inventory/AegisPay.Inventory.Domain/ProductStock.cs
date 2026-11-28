using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Inventory.Domain;

public sealed class ProductStock : AuditableAggregateRoot
{
    private ProductStock() { }

    private ProductStock(Guid id, string sku, string name, decimal unitPrice, int initialQuantity)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("PRODUCT_INVALID_SKU", "SKU is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("PRODUCT_INVALID_NAME", "Product name is required.");
        if (unitPrice <= 0)
            throw new DomainException("PRODUCT_INVALID_PRICE", "UnitPrice must be greater than zero.");
        if (initialQuantity < 0)
            throw new DomainException("PRODUCT_INVALID_QUANTITY", "Initial quantity cannot be negative.");

        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        UnitPrice = unitPrice;
        AvailableQuantity = initialQuantity;
        ReservedQuantity = 0;
    }

    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int AvailableQuantity { get; private set; }
    public int ReservedQuantity { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static ProductStock Create(string sku, string name, decimal unitPrice, int initialQuantity) =>
        new(Guid.NewGuid(), sku, name, unitPrice, initialQuantity);

    public static ProductStock CreateForProduct(Guid productId, string sku, string name, decimal unitPrice, int initialQuantity) =>
        new(productId, sku, name, unitPrice, initialQuantity);

    public Result<StockReservation> Reserve(Guid orderId, int quantity, DateTime utcNow)
    {
        if (quantity <= 0)
        {
            return Result.Failure<StockReservation>(new Error(
                "INVALID_QUANTITY",
                "Reservation quantity must be greater than zero."));
        }

        if (AvailableQuantity < quantity)
        {
            RaiseDomainEvent(new InventoryReservationFailedDomainEvent(
                Guid.NewGuid(), utcNow, orderId, Id, "Insufficient stock."));

            return Result.Failure<StockReservation>(new Error(
                "INSUFFICIENT_STOCK",
                $"Insufficient stock for '{Sku}'. Available: {AvailableQuantity}, Requested: {quantity}."));
        }

        AvailableQuantity -= quantity;
        ReservedQuantity += quantity;

        var reservation = new StockReservation(Guid.NewGuid(), orderId, Id, quantity, utcNow);
        RaiseDomainEvent(new InventoryReservedDomainEvent(Guid.NewGuid(), utcNow, orderId, Id, quantity));

        return Result.Success(reservation);
    }

    public Result Release(StockReservation reservation, DateTime utcNow)
    {
        if (reservation.ProductId != Id)
        {
            return Result.Failure(new Error("PRODUCT_MISMATCH", "Reservation does not belong to this product."));
        }

        var releaseResult = reservation.Release();
        if (releaseResult.IsFailure)
        {
            return releaseResult;
        }

        AvailableQuantity += reservation.Quantity;
        ReservedQuantity = Math.Max(0, ReservedQuantity - reservation.Quantity);
        RaiseDomainEvent(new InventoryReleasedDomainEvent(
            Guid.NewGuid(), utcNow, reservation.OrderId, Id, reservation.Quantity));

        return Result.Success();
    }

    public void Restock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("INVALID_RESTOCK_QUANTITY", "Restock quantity must be positive.");

        AvailableQuantity += quantity;
    }
}
