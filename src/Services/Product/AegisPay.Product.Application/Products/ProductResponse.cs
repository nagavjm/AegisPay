namespace AegisPay.Product.Application.Products;

public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    string Description,
    string Category,
    decimal Price,
    string Currency,
    string ImageUrl,
    bool IsActive,
    bool IsAvailable,
    DateTime CreatedAtUtc)
{
    public static ProductResponse FromDomain(Domain.Product product) =>
        new(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.Category,
            product.Price,
            product.Currency,
            product.ImageUrl,
            product.IsActive,
            product.IsAvailable,
            product.CreatedAtUtc);
}

public sealed record PagedProductResponse(
    IReadOnlyList<ProductResponse> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
