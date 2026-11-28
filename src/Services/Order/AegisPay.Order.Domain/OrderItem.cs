using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Order.Domain;

public sealed class OrderItem : Entity
{
    private OrderItem() { }

    internal OrderItem(Guid id, Guid productId, string productName, decimal unitPrice, int quantity)
        : base(id)
    {
        if (productId == Guid.Empty)
            throw new DomainException("ORDER_ITEM_INVALID_PRODUCT", "ProductId cannot be empty.");
        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("ORDER_ITEM_INVALID_NAME", "ProductName is required.");
        if (unitPrice <= 0)
            throw new DomainException("ORDER_ITEM_INVALID_PRICE", "UnitPrice must be greater than zero.");
        if (quantity <= 0)
            throw new DomainException("ORDER_ITEM_INVALID_QUANTITY", "Quantity must be greater than zero.");

        ProductId = productId;
        ProductName = productName.Trim();
        UnitPrice = unitPrice;
        Quantity = quantity;
    }

    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal => UnitPrice * Quantity;
}
