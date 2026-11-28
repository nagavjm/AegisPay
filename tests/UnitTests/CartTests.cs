using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Cart.Application.Abstractions;
using AegisPay.Cart.Application.Carts.AddCartItem;
using AegisPay.Cart.Application.Carts.ClearCart;
using AegisPay.Cart.Application.Carts.RemoveCartItem;
using AegisPay.Cart.Application.Carts.UpdateCartItemQuantity;
using AegisPay.Cart.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.UnitTests;

public sealed class CartTests
{
    private sealed class StubCatalogClient(Dictionary<Guid, CatalogProductSnapshot> products) : IProductCatalogClient
    {
        public Task<CatalogProductSnapshot?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default) =>
            Task.FromResult(products.GetValueOrDefault(productId));
    }

    private static CartDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<CartDbContext>()
            .UseInMemoryDatabase($"CartDb_{Guid.NewGuid()}")
            .Options;
        return new CartDbContext(options);
    }

    [Fact]
    public async Task AddToCart_SameProductTwice_ShouldIncrementQuantityWithoutDuplicateLines()
    {
        await using var db = CreateDbContext();
        var repo = new CartRepository(db);
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var catalog = new StubCatalogClient(new Dictionary<Guid, CatalogProductSnapshot>
        {
            [productId] = new(productId, "AegisBook", 1000m, "USD", "https://img/1.png", true, true)
        });

        var handler = new AddCartItemCommandHandler(repo, catalog, db, TimeProvider.System);

        var first = await handler.Handle(new AddCartItemCommand(customerId, productId, 1), CancellationToken.None);
        var second = await handler.Handle(new AddCartItemCommand(customerId, productId, 2), CancellationToken.None);

        Assert.Single(second.Items);
        Assert.Equal(3, second.Items[0].Quantity);
        Assert.Equal(3000m, second.Subtotal);
        Assert.Equal(3000m, second.TotalAmount);
        Assert.Equal(first.CartId, second.CartId);
    }

    [Fact]
    public async Task UpdateQuantityAndRemoveItem_ShouldRecalculateTotals()
    {
        await using var db = CreateDbContext();
        var repo = new CartRepository(db);
        var p1 = Guid.NewGuid();
        var p2 = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var catalog = new StubCatalogClient(new Dictionary<Guid, CatalogProductSnapshot>
        {
            [p1] = new(p1, "Keyboard", 150m, "USD", "https://img/k.png", true, true),
            [p2] = new(p2, "Mouse", 50m, "USD", "https://img/m.png", true, true)
        });

        var addHandler = new AddCartItemCommandHandler(repo, catalog, db, TimeProvider.System);
        await addHandler.Handle(new AddCartItemCommand(customerId, p1, 1), CancellationToken.None);
        await addHandler.Handle(new AddCartItemCommand(customerId, p2, 2), CancellationToken.None);

        var updateHandler = new UpdateCartItemQuantityCommandHandler(repo, db, TimeProvider.System);
        var updated = await updateHandler.Handle(new UpdateCartItemQuantityCommand(customerId, p1, 2), CancellationToken.None);

        Assert.Equal(400m, updated.Subtotal);

        var removeHandler = new RemoveCartItemCommandHandler(repo, db, TimeProvider.System);
        var afterRemove = await removeHandler.Handle(new RemoveCartItemCommand(customerId, p2), CancellationToken.None);

        Assert.Single(afterRemove.Items);
        Assert.Equal(300m, afterRemove.Subtotal);
    }

    [Fact]
    public void CartOwnershipAndExpiration_ShouldBeEnforced()
    {
        var now = DateTime.UtcNow;
        var ownerId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var cart = Cart.Domain.Cart.Create(ownerId, now, TimeSpan.FromMinutes(30));

        Assert.Throws<DomainException>(() => cart.EnsureOwnership(otherId));
        Assert.True(cart.IsExpired(now.AddMinutes(31)));
        Assert.Throws<DomainException>(() => cart.AddOrIncrementItem(Guid.NewGuid(), "Item", "img", 10m, "USD", 1, now.AddMinutes(31)));
    }

    [Fact]
    public async Task ClearCart_ShouldClearItemsAndMarkCleared()
    {
        await using var db = CreateDbContext();
        var repo = new CartRepository(db);
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var catalog = new StubCatalogClient(new Dictionary<Guid, CatalogProductSnapshot>
        {
            [productId] = new(productId, "Token", 59m, "USD", "https://img/t.png", true, true)
        });

        var addHandler = new AddCartItemCommandHandler(repo, catalog, db, TimeProvider.System);
        await addHandler.Handle(new AddCartItemCommand(customerId, productId, 1), CancellationToken.None);

        var clearHandler = new ClearCartCommandHandler(repo, db, TimeProvider.System);
        var result = await clearHandler.Handle(new ClearCartCommand(customerId), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(await repo.GetActiveByCustomerIdAsync(customerId));
    }
}
