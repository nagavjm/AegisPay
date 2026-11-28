using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Product.Domain;

public sealed class Product : AuditableAggregateRoot
{
    private Product() { }

    private Product(
        Guid id,
        string sku,
        string name,
        string description,
        string category,
        decimal price,
        string currency,
        string imageUrl,
        bool isAvailable,
        DateTime utcNow)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new DomainException("PRODUCT_INVALID_SKU", "SKU is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("PRODUCT_INVALID_NAME", "Product name is required.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("PRODUCT_INVALID_DESCRIPTION", "Product description is required.");
        if (string.IsNullOrWhiteSpace(category))
            throw new DomainException("PRODUCT_INVALID_CATEGORY", "Product category is required.");
        if (price <= 0)
            throw new DomainException("PRODUCT_INVALID_PRICE", "Price must be greater than zero.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new DomainException("PRODUCT_INVALID_CURRENCY", "Currency must be a 3-letter ISO code.");

        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = description.Trim();
        Category = category.Trim();
        Price = price;
        Currency = currency.Trim().ToUpperInvariant();
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl)
            ? "https://placehold.co/600x400?text=AegisPay+Product"
            : imageUrl.Trim();
        IsActive = true;
        IsAvailable = isAvailable;

        RaiseDomainEvent(new ProductCreatedDomainEvent(Guid.NewGuid(), utcNow, Id, Sku, Name, Price));
    }

    public string Sku { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public decimal Price { get; private set; }
    public string Currency { get; private set; } = "USD";
    public string ImageUrl { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public bool IsAvailable { get; private set; }

    public static Product Create(
        string sku,
        string name,
        string description,
        string category,
        decimal price,
        string currency,
        string imageUrl,
        bool isAvailable,
        DateTime utcNow) =>
        new(Guid.NewGuid(), sku, name, description, category, price, currency, imageUrl, isAvailable, utcNow);

    public static Product CreateWithId(
        Guid id,
        string sku,
        string name,
        string description,
        string category,
        decimal price,
        string currency,
        string imageUrl,
        bool isAvailable,
        DateTime utcNow) =>
        new(id, sku, name, description, category, price, currency, imageUrl, isAvailable, utcNow);

    public void Update(
        string name,
        string description,
        string category,
        decimal price,
        string currency,
        string imageUrl,
        bool isAvailable,
        DateTime utcNow)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("PRODUCT_INVALID_NAME", "Product name is required.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("PRODUCT_INVALID_DESCRIPTION", "Product description is required.");
        if (string.IsNullOrWhiteSpace(category))
            throw new DomainException("PRODUCT_INVALID_CATEGORY", "Product category is required.");
        if (price <= 0)
            throw new DomainException("PRODUCT_INVALID_PRICE", "Price must be greater than zero.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
            throw new DomainException("PRODUCT_INVALID_CURRENCY", "Currency must be a 3-letter ISO code.");

        Name = name.Trim();
        Description = description.Trim();
        Category = category.Trim();
        Price = price;
        Currency = currency.Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(imageUrl))
        {
            ImageUrl = imageUrl.Trim();
        }
        IsAvailable = isAvailable;

        RaiseDomainEvent(new ProductUpdatedDomainEvent(Guid.NewGuid(), utcNow, Id, Price));
    }

    public void Activate(DateTime utcNow)
    {
        if (IsActive) return;
        IsActive = true;
        RaiseDomainEvent(new ProductActivationChangedDomainEvent(Guid.NewGuid(), utcNow, Id, true));
    }

    public void Deactivate(DateTime utcNow)
    {
        if (!IsActive) return;
        IsActive = false;
        RaiseDomainEvent(new ProductActivationChangedDomainEvent(Guid.NewGuid(), utcNow, Id, false));
    }

    public void SetAvailability(bool isAvailable) => IsAvailable = isAvailable;
}
