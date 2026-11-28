using System.Text.Json;
using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.BuildingBlocks.Contracts;
using AegisPay.Cart.Application;
using AegisPay.Cart.Application.Abstractions;
using AegisPay.Cart.Application.Carts.AddCartItem;
using AegisPay.Cart.Domain;
using AegisPay.Cart.Infrastructure.Messaging;
using AegisPay.Cart.Infrastructure.Persistence;
using AegisPay.Inventory.Application;
using AegisPay.Inventory.Application.Products.CreateProductStock;
using AegisPay.Inventory.Application.Reservations.ReserveInventory;
using AegisPay.Inventory.Domain;
using AegisPay.Inventory.Infrastructure.Messaging;
using AegisPay.Inventory.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AegisPay.UnitTests;

public sealed class EventDrivenMessagingTests
{
    private sealed class StubCartCatalogClient(Guid productId) : IProductCatalogClient
    {
        public Task<CatalogProductSnapshot?> GetProductAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult<CatalogProductSnapshot?>(
                id == productId ? new(productId, "AegisBook", 1499m, "USD", "img", true, true) : null);
    }

    [Fact]
    public async Task CartInboxProcessor_OrderConfirmedEvent_ShouldClearCartIdempotently()
    {
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<CartDbContext>(o => o.UseInMemoryDatabase($"CartInbox_{Guid.NewGuid()}"));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CartDbContext>());
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddSingleton<IProductCatalogClient>(new StubCartCatalogClient(productId));
        services.AddCartApplication();
        services.AddScoped<CartInboxProcessor>();

        using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var inbox = scope.ServiceProvider.GetRequiredService<CartInboxProcessor>();
        var repo = scope.ServiceProvider.GetRequiredService<ICartRepository>();

        await sender.Send(new AddCartItemCommand(customerId, productId, 1));
        Assert.NotNull(await repo.GetActiveByCustomerIdAsync(customerId));

        var evt = new OrderConfirmedIntegrationEvent(
            Guid.NewGuid(), DateTime.UtcNow, "corr-1", Guid.NewGuid(), customerId, 1499m, "USD");
        var payload = JsonSerializer.Serialize(evt);

        var first = await inbox.ProcessEventAsync(evt.EventId, nameof(OrderConfirmedIntegrationEvent), payload);
        var duplicate = await inbox.ProcessEventAsync(evt.EventId, nameof(OrderConfirmedIntegrationEvent), payload);

        Assert.True(first);
        Assert.False(duplicate);
        Assert.Null(await repo.GetActiveByCustomerIdAsync(customerId));
    }

    [Fact]
    public async Task InventoryInboxProcessor_PaymentFailedEvent_ShouldReleaseStockIdempotently()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<InventoryDbContext>(o => o.UseInMemoryDatabase($"InvInbox_{Guid.NewGuid()}"));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<InventoryDbContext>());
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddInventoryApplication();
        services.AddScoped<InventoryInboxProcessor>();

        using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var inbox = scope.ServiceProvider.GetRequiredService<InventoryInboxProcessor>();
        var repo = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();

        var product = await sender.Send(new CreateProductStockCommand("SKU-EVT", "Event Item", 100m, 10));
        var orderId = Guid.NewGuid();
        await sender.Send(new ReserveInventoryCommand(orderId, product.Id, 3));

        var reserved = await repo.GetProductByIdAsync(product.Id);
        Assert.Equal(7, reserved!.AvailableQuantity);

        var evt = new PaymentFailedIntegrationEvent(Guid.NewGuid(), DateTime.UtcNow, "corr-2", orderId, "Declined");
        var payload = JsonSerializer.Serialize(evt);

        var first = await inbox.ProcessEventAsync(evt.EventId, nameof(PaymentFailedIntegrationEvent), payload);
        var duplicate = await inbox.ProcessEventAsync(evt.EventId, nameof(PaymentFailedIntegrationEvent), payload);

        Assert.True(first);
        Assert.False(duplicate);

        var released = await repo.GetProductByIdAsync(product.Id);
        Assert.Equal(10, released!.AvailableQuantity);
    }
}
