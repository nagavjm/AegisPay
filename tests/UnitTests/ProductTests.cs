using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Product.Application.Products.Activation;
using AegisPay.Product.Application.Products.CreateProduct;
using AegisPay.Product.Application.Products.GetProducts;
using AegisPay.Product.Domain;
using AegisPay.Product.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AegisPay.UnitTests;

public sealed class ProductTests
{
    private static ProductDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseInMemoryDatabase($"ProductDb_{Guid.NewGuid()}")
            .Options;
        return new ProductDbContext(options);
    }

    [Fact]
    public async Task GetProducts_ShouldFilterActiveSearchCategoryAndSortByPrice()
    {
        await using var db = CreateDbContext();
        await ProductDbSeeder.SeedAsync(db, TimeProvider.System);
        var repo = new ProductRepository(db);

        // Deactivate one Electronics item to verify ActiveOnly filtering
        var monitor = await repo.GetBySkuAsync("AEGIS-MON-004");
        Assert.NotNull(monitor);
        monitor!.Deactivate(DateTime.UtcNow);
        await db.SaveChangesAsync();

        var handler = new GetProductsQueryHandler(repo);
        var result = await handler.Handle(
            new GetProductsQuery(Search: "Aegis", Category: "Electronics", SortBy: "price_desc", Page: 1, PageSize: 10),
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("AEGIS-LAP-001", result.Items[0].Sku);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task CreateProduct_WithDuplicateSku_ShouldThrowDomainException()
    {
        await using var db = CreateDbContext();
        var repo = new ProductRepository(db);
        var handler = new CreateProductCommandHandler(repo, db, TimeProvider.System);

        await handler.Handle(
            new CreateProductCommand("SKU-100", "Widget", "Desc", "Tools", 25m),
            CancellationToken.None);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new CreateProductCommand("sku-100", "Widget 2", "Desc", "Tools", 30m),
            CancellationToken.None));
    }

    [Fact]
    public async Task ActivateAndDeactivate_ShouldToggleIsActive()
    {
        await using var db = CreateDbContext();
        var repo = new ProductRepository(db);
        var createHandler = new CreateProductCommandHandler(repo, db, TimeProvider.System);
        var created = await createHandler.Handle(
            new CreateProductCommand("SKU-200", "Token", "Hardware token", "Security", 49m),
            CancellationToken.None);

        var activationHandler = new ProductActivationCommandHandlers(repo, db, TimeProvider.System);
        await activationHandler.Handle(new DeactivateProductCommand(created.Id), CancellationToken.None);

        var afterDeactivate = await repo.GetByIdAsync(created.Id);
        Assert.False(afterDeactivate!.IsActive);

        await activationHandler.Handle(new ActivateProductCommand(created.Id), CancellationToken.None);
        var afterActivate = await repo.GetByIdAsync(created.Id);
        Assert.True(afterActivate!.IsActive);
    }

    [Fact]
    public async Task CachedProductRepository_ShouldCacheListAndInvalidateOnSave()
    {
        var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var invalidator = new ProductCacheInvalidationInterceptor(cache, NullLogger<ProductCacheInvalidationInterceptor>.Instance);

        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseInMemoryDatabase($"CachedProductDb_{Guid.NewGuid()}")
            .AddInterceptors(invalidator)
            .Options;

        await using var db = new ProductDbContext(options);
        await ProductDbSeeder.SeedAsync(db, TimeProvider.System);

        var cachedRepo = new CachedProductRepository(
            new ProductRepository(db),
            cache,
            NullLogger<CachedProductRepository>.Instance);

        var first = await cachedRepo.ListAsync(new ProductQueryFilter(null, null, null, true, 1, 12));
        Assert.Equal(6, first.TotalCount);

        // Deactivate one product via tracked GetByIdAsync + SaveChangesAsync (triggers invalidation)
        var tracked = await cachedRepo.GetBySkuAsync("AEGIS-SEC-006");
        tracked!.Deactivate(DateTime.UtcNow);
        await db.SaveChangesAsync();

        var afterDeactivate = await cachedRepo.ListAsync(new ProductQueryFilter(null, null, null, true, 1, 12));
        Assert.Equal(5, afterDeactivate.TotalCount);
    }
}
