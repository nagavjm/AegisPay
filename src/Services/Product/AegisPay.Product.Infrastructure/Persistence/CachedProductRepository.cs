using System.Text.Json;
using AegisPay.Product.Domain;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace AegisPay.Product.Infrastructure.Persistence;

public sealed class CachedProductRepository(
    ProductRepository inner,
    IDistributedCache cache,
    ILogger<CachedProductRepository> logger) : IProductRepository
{
    internal const string CategoriesKey = "product:categories";
    internal const string CatalogVersionKey = "product:catalog:version";

    private static readonly DistributedCacheEntryOptions ListCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
    };

    private static readonly DistributedCacheEntryOptions CategoriesCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
    };

    private sealed record CachedProductDto(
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
        DateTime CreatedAtUtc);

    private sealed record CachedProductPage(List<CachedProductDto> Items, int TotalCount);

    // Tracked reads for commands must bypass cache so EF Core ChangeTracker tracks mutations.
    public Task<Domain.Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        inner.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Domain.Product>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default) =>
        inner.GetByIdsAsync(ids, cancellationToken);

    public Task<Domain.Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken = default) =>
        inner.GetBySkuAsync(sku, cancellationToken);

    public Task AddAsync(Domain.Product product, CancellationToken cancellationToken = default) =>
        inner.AddAsync(product, cancellationToken);

    public async Task<(IReadOnlyList<Domain.Product> Items, int TotalCount)> ListAsync(
        ProductQueryFilter filter,
        CancellationToken cancellationToken = default)
    {
        var version = await GetCatalogVersionAsync(cancellationToken);
        var cacheKey = $"product:list:v{version}:{filter.Search ?? ""}:{filter.Category ?? ""}:{filter.SortBy ?? ""}:{filter.ActiveOnly}:{filter.Page}:{filter.PageSize}";

        try
        {
            var cachedJson = await cache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrEmpty(cachedJson))
            {
                var cached = JsonSerializer.Deserialize<CachedProductPage>(cachedJson);
                if (cached is not null)
                {
                    var items = cached.Items.Select(ToDomain).ToList();
                    return (items, cached.TotalCount);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis cache read failed for {CacheKey}; falling back to database.", cacheKey);
        }

        var result = await inner.ListAsync(filter, cancellationToken);

        try
        {
            var dto = new CachedProductPage(
                result.Items.Select(p => new CachedProductDto(
                    p.Id, p.Sku, p.Name, p.Description, p.Category,
                    p.Price, p.Currency, p.ImageUrl, p.IsActive, p.IsAvailable, p.CreatedAtUtc)).ToList(),
                result.TotalCount);

            await cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(dto), ListCacheOptions, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis cache write failed for {CacheKey}.", cacheKey);
        }

        return result;
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var cachedJson = await cache.GetStringAsync(CategoriesKey, cancellationToken);
            if (!string.IsNullOrEmpty(cachedJson))
            {
                var cached = JsonSerializer.Deserialize<List<string>>(cachedJson);
                if (cached is not null) return cached;
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis cache read failed for {CacheKey}.", CategoriesKey);
        }

        var categories = await inner.GetCategoriesAsync(cancellationToken);

        try
        {
            await cache.SetStringAsync(CategoriesKey, JsonSerializer.Serialize(categories), CategoriesCacheOptions, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis cache write failed for {CacheKey}.", CategoriesKey);
        }

        return categories;
    }

    private async Task<string> GetCatalogVersionAsync(CancellationToken cancellationToken)
    {
        try
        {
            var version = await cache.GetStringAsync(CatalogVersionKey, cancellationToken);
            if (!string.IsNullOrEmpty(version)) return version;

            version = "1";
            await cache.SetStringAsync(CatalogVersionKey, version, cancellationToken);
            return version;
        }
        catch
        {
            return "1";
        }
    }

    private static Domain.Product ToDomain(CachedProductDto dto)
    {
        var product = Domain.Product.CreateWithId(
            dto.Id, dto.Sku, dto.Name, dto.Description, dto.Category,
            dto.Price, dto.Currency, dto.ImageUrl, dto.IsAvailable, dto.CreatedAtUtc);

        if (!dto.IsActive)
        {
            product.Deactivate(dto.CreatedAtUtc);
        }

        product.ClearDomainEvents();
        return product;
    }
}
