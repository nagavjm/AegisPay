using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Cart.Domain;

public sealed class CartItem : Entity
{
    private CartItem() { }

    internal CartItem(
        Guid id,
        Guid cartId,
        Guid productId,
        string productName,
        string imageUrl,
        decimal unitPrice,
        string currency,
        int quantity,
        DateTime utcNow)
        : base(id)
    {
        if (productId == Guid.Empty)
            throw new DomainException("CART_INVALID_PRODUCT", "ProductId cannot be empty.");
        if (string.IsNullOrWhiteSpace(productName))
            throw new DomainException("CART_INVALID_PRODUCT_NAME", "ProductName is required.");
        if (unitPrice <= 0)
            throw new DomainException("CART_INVALID_PRICE", "UnitPrice must be greater than zero.");
        if (quantity <= 0)
            throw new DomainException("CART_INVALID_QUANTITY", "Quantity must be greater than zero.");

        CartId = cartId;
        ProductId = productId;
        ProductName = productName.Trim();
        ImageUrl = imageUrl;
        UnitPrice = unitPrice;
        Currency = string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant();
        Quantity = quantity;
        AddedAtUtc = utcNow;
        UpdatedAtUtc = utcNow;
    }

    public Guid CartId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public string ImageUrl { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public string Currency { get; private set; } = "USD";
    public int Quantity { get; private set; }
    public DateTime AddedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public decimal LineTotal => UnitPrice * Quantity;

    internal void IncreaseQuantity(int delta, decimal latestUnitPrice, string latestName, string latestImageUrl, DateTime utcNow)
    {
        if (delta <= 0)
            throw new DomainException("CART_INVALID_QUANTITY", "Quantity increment must be greater than zero.");

        Quantity += delta;
        UnitPrice = latestUnitPrice;
        ProductName = latestName;
        ImageUrl = latestImageUrl;
        UpdatedAtUtc = utcNow;
    }

    internal void SetQuantity(int quantity, DateTime utcNow)
    {
        if (quantity <= 0)
            throw new DomainException("CART_INVALID_QUANTITY", "Quantity must be greater than zero.");

        Quantity = quantity;
        UpdatedAtUtc = utcNow;
    }

    internal void RefreshSnapshot(string productName, string imageUrl, decimal unitPrice, DateTime utcNow)
    {
        ProductName = productName;
        ImageUrl = imageUrl;
        UnitPrice = unitPrice;
        UpdatedAtUtc = utcNow;
    }
}
