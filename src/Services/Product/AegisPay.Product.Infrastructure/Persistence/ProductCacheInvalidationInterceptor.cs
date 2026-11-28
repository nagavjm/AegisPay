using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace AegisPay.Product.Infrastructure.Persistence;

public sealed class ProductCacheInvalidationInterceptor(
    IDistributedCache cache,
    ILogger<ProductCacheInvalidationInterceptor> logger) : SaveChangesInterceptor
{
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (result > 0 && eventData.Context is not null)
        {
            try
            {
                await cache.RemoveAsync(CachedProductRepository.CategoriesKey, cancellationToken);
                await cache.SetStringAsync(
                    CachedProductRepository.CatalogVersionKey,
                    Guid.NewGuid().ToString("N")[..8],
                    cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to invalidate Product Redis cache after SaveChanges.");
            }
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }
}
