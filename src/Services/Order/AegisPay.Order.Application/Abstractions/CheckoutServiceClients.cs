namespace AegisPay.Order.Application.Abstractions;

public sealed record CartItemSnapshot(Guid ProductId, string ProductName, decimal UnitPrice, string Currency, int Quantity);

public sealed record CartSnapshot(
    Guid CartId,
    Guid CustomerId,
    string Status,
    string Currency,
    decimal DiscountAmount,
    DateTime ExpiresAtUtc,
    IReadOnlyList<CartItemSnapshot> Items);

public sealed record ProductSnapshot(
    Guid Id,
    string Name,
    decimal Price,
    string Currency,
    bool IsActive,
    bool IsAvailable);

public sealed record InventoryAvailabilitySnapshot(Guid ProductId, int AvailableQuantity);

public sealed record PaymentAttemptResult(
    Guid PaymentId,
    string Status,
    string? ProviderReference,
    string? FailureReason);

public interface ICartServiceClient
{
    Task<CartSnapshot?> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default);
}

public interface IProductCatalogClient
{
    Task<IReadOnlyList<ProductSnapshot>> GetProductsByIdsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default);
}

public interface IInventoryServiceClient
{
    Task<InventoryAvailabilitySnapshot?> GetAvailabilityAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<bool> ReserveAsync(Guid orderId, Guid productId, int quantity, CancellationToken cancellationToken = default);
    Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken = default);
}

public interface IPaymentServiceClient
{
    Task<PaymentAttemptResult> ProcessPaymentAsync(
        Guid orderId,
        Guid customerId,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<PaymentAttemptResult> ReconcilePaymentAsync(
        Guid paymentId,
        CancellationToken cancellationToken = default);
}
