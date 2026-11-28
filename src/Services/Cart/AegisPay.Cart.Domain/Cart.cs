using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Cart.Domain;

public sealed class Cart : AuditableAggregateRoot
{
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromDays(7);
    private readonly List<CartItem> _items = [];

    private Cart() { }

    private Cart(Guid id, Guid customerId, DateTime utcNow, TimeSpan? lifetime = null)
        : base(id)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("CART_INVALID_CUSTOMER", "CustomerId cannot be empty.");

        CustomerId = customerId;
        Status = CartStatus.Active;
        ExpiresAtUtc = utcNow.Add(lifetime ?? DefaultLifetime);
    }

    public Guid CustomerId { get; private set; }
    public CartStatus Status { get; private set; }
    public DateTime ExpiresAtUtc { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public IReadOnlyCollection<CartItem> Items => _items.AsReadOnly();

    public decimal Subtotal => _items.Sum(i => i.LineTotal);
    public decimal TotalAmount => Math.Max(0m, Subtotal - DiscountAmount);
    public string Currency => _items.FirstOrDefault()?.Currency ?? "USD";

    public static Cart Create(Guid customerId, DateTime utcNow, TimeSpan? lifetime = null) =>
        new(Guid.NewGuid(), customerId, utcNow, lifetime);

    public bool IsExpired(DateTime utcNow) => Status == CartStatus.Expired || utcNow >= ExpiresAtUtc;

    public void EnsureOwnership(Guid customerId)
    {
        if (CustomerId != customerId)
            throw new DomainException("CART_OWNERSHIP_DENIED", "Cart does not belong to the authenticated customer.");
    }

    public void EnsureActive(DateTime utcNow)
    {
        if (Status == CartStatus.Cleared)
            throw new DomainException("CART_ALREADY_CLEARED", "Cart has already been cleared.");
        if (IsExpired(utcNow))
        {
            Status = CartStatus.Expired;
            throw new DomainException("CART_EXPIRED", "Cart has expired.");
        }
    }

    public CartItem AddOrIncrementItem(
        Guid productId,
        string productName,
        string imageUrl,
        decimal unitPrice,
        string currency,
        int quantity,
        DateTime utcNow)
    {
        EnsureActive(utcNow);
        if (quantity <= 0)
            throw new DomainException("CART_INVALID_QUANTITY", "Quantity must be greater than zero.");

        var existing = _items.FirstOrDefault(i => i.ProductId == productId);
        if (existing is not null)
        {
            existing.IncreaseQuantity(quantity, unitPrice, productName, imageUrl, utcNow);
            ExtendExpiration(utcNow);
            RaiseDomainEvent(new CartItemAddedDomainEvent(Guid.NewGuid(), utcNow, Id, CustomerId, productId, existing.Quantity));
            return existing;
        }

        var item = new CartItem(
            Guid.NewGuid(),
            Id,
            productId,
            productName,
            imageUrl,
            unitPrice,
            currency,
            quantity,
            utcNow);

        _items.Add(item);
        ExtendExpiration(utcNow);
        RaiseDomainEvent(new CartItemAddedDomainEvent(Guid.NewGuid(), utcNow, Id, CustomerId, productId, quantity));
        return item;
    }

    public void UpdateItemQuantity(Guid productId, int quantity, DateTime utcNow)
    {
        EnsureActive(utcNow);
        if (quantity <= 0)
            throw new DomainException("CART_INVALID_QUANTITY", "Quantity must be greater than zero.");

        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new NotFoundException(nameof(CartItem), productId);

        item.SetQuantity(quantity, utcNow);
        ExtendExpiration(utcNow);
    }

    public void RemoveItem(Guid productId, DateTime utcNow)
    {
        EnsureActive(utcNow);
        var item = _items.FirstOrDefault(i => i.ProductId == productId)
            ?? throw new NotFoundException(nameof(CartItem), productId);

        _items.Remove(item);
        ExtendExpiration(utcNow);
    }

    public void ApplyDiscount(decimal discountAmount)
    {
        if (discountAmount < 0)
            throw new DomainException("CART_INVALID_DISCOUNT", "Discount cannot be negative.");

        DiscountAmount = Math.Min(discountAmount, Subtotal);
    }

    public void Clear(DateTime utcNow)
    {
        _items.Clear();
        DiscountAmount = 0m;
        Status = CartStatus.Cleared;
        RaiseDomainEvent(new CartClearedDomainEvent(Guid.NewGuid(), utcNow, Id, CustomerId));
    }

    private void ExtendExpiration(DateTime utcNow) =>
        ExpiresAtUtc = utcNow.Add(DefaultLifetime);
}
