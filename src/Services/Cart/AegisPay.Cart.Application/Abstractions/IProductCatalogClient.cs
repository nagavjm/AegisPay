namespace AegisPay.Cart.Application.Abstractions;

public sealed record CatalogProductSnapshot(
    Guid Id,
    string Name,
    decimal Price,
    string Currency,
    string ImageUrl,
    bool IsActive,
    bool IsAvailable);

public interface IProductCatalogClient
{
    Task<CatalogProductSnapshot?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default);
}
