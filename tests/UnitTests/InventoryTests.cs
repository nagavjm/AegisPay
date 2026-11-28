using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Inventory.Application;
using AegisPay.Inventory.Application.Products.CreateProductStock;
using AegisPay.Inventory.Application.Reservations.ReleaseInventory;
using AegisPay.Inventory.Application.Reservations.ReserveInventory;
using AegisPay.Inventory.Domain;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.UnitTests;

public sealed class InventoryTests
{
    private sealed class InMemoryInventoryRepository : IInventoryRepository
    {
        private readonly Dictionary<Guid, ProductStock> _products = [];
        private readonly List<StockReservation> _reservations = [];

        public Task AddProductAsync(ProductStock product, CancellationToken cancellationToken = default)
        {
            _products[product.Id] = product;
            return Task.CompletedTask;
        }

        public Task<ProductStock?> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_products.GetValueOrDefault(productId));

        public Task<ProductStock?> GetProductByIdReadOnlyAsync(Guid productId, CancellationToken cancellationToken = default) =>
            Task.FromResult(_products.GetValueOrDefault(productId));

        public Task AddReservationAsync(StockReservation reservation, CancellationToken cancellationToken = default)
        {
            _reservations.Add(reservation);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<StockReservation>> GetReservationsByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<StockReservation>>(_reservations.Where(r => r.OrderId == orderId).ToList());
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    [Fact]
    public void Reserve_MoreThanAvailable_PreventsOverselling()
    {
        var product = ProductStock.Create("SKU-001", "Laptop", 1000m, 5);
        var result = product.Reserve(Guid.NewGuid(), 6, DateTime.UtcNow);

        Assert.True(result.IsFailure);
        Assert.Equal("INSUFFICIENT_STOCK", result.Error.Code);
        Assert.Equal(5, product.AvailableQuantity);
        Assert.Equal(0, product.ReservedQuantity);
    }

    [Fact]
    public async Task ReserveAndRelease_ThroughMediatR_RestoresAvailableStock()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IInventoryRepository, InMemoryInventoryRepository>();
        services.AddSingleton<IUnitOfWork, FakeUnitOfWork>();
        services.AddInventoryApplication();

        using var sp = services.BuildServiceProvider();
        var sender = sp.GetRequiredService<ISender>();

        var product = await sender.Send(new CreateProductStockCommand("SKU-100", "Mouse", 50m, 10));
        var orderId = Guid.NewGuid();

        var reserveResult = await sender.Send(new ReserveInventoryCommand(orderId, product.Id, 4));
        Assert.True(reserveResult.IsSuccess);

        var releaseResult = await sender.Send(new ReleaseInventoryCommand(orderId));
        Assert.True(releaseResult.IsSuccess);

        var repo = sp.GetRequiredService<IInventoryRepository>();
        var updated = await repo.GetProductByIdReadOnlyAsync(product.Id);
        Assert.Equal(10, updated!.AvailableQuantity);
        Assert.Equal(0, updated.ReservedQuantity);
    }
}
