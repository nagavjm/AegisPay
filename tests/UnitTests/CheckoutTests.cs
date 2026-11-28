using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Application.Abstractions;
using AegisPay.Order.Application.Checkout;
using AegisPay.Order.Domain;
using AegisPay.Order.Infrastructure.Persistence;
using AegisPay.Payment.Application.Abstractions;
using AegisPay.Payment.Application.Payments.ProcessPayment;
using AegisPay.Payment.Application.Payments.ReconcilePayment;
using AegisPay.Payment.Domain;
using AegisPay.Payment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.UnitTests;

public sealed class CheckoutTests
{
    private sealed class StubCartClient(CartSnapshot? cart) : ICartServiceClient
    {
        public bool Cleared { get; private set; }
        public Task<CartSnapshot?> GetCartAsync(Guid customerId, CancellationToken ct = default) => Task.FromResult(cart);
        public Task ClearCartAsync(Guid customerId, CancellationToken ct = default)
        {
            Cleared = true;
            return Task.CompletedTask;
        }
    }

    private sealed class StubProductClient(IReadOnlyList<ProductSnapshot> products) : IProductCatalogClient
    {
        public Task<IReadOnlyList<ProductSnapshot>> GetProductsByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
            Task.FromResult(products);
    }

    private sealed class StubInventoryClient(int availableStock, bool reserveSucceeds = true) : IInventoryServiceClient
    {
        public bool ReservedCalled { get; private set; }
        public bool ReleasedCalled { get; private set; }

        public Task<InventoryAvailabilitySnapshot?> GetAvailabilityAsync(Guid productId, CancellationToken ct = default) =>
            Task.FromResult<InventoryAvailabilitySnapshot?>(new(productId, availableStock));

        public Task<bool> ReserveAsync(Guid orderId, Guid productId, int quantity, CancellationToken ct = default)
        {
            ReservedCalled = true;
            return Task.FromResult(reserveSucceeds);
        }

        public Task ReleaseAsync(Guid orderId, CancellationToken ct = default)
        {
            ReleasedCalled = true;
            return Task.CompletedTask;
        }
    }

    private sealed class StubPaymentClient(string status, string? providerRef = "SIM-OK", string? failureReason = null) : IPaymentServiceClient
    {
        public int ChargeCalls { get; private set; }
        public Task<PaymentAttemptResult> ProcessPaymentAsync(Guid orderId, Guid customerId, decimal amount, string currency, string idempotencyKey, CancellationToken ct = default)
        {
            ChargeCalls++;
            return Task.FromResult(new PaymentAttemptResult(Guid.NewGuid(), status, providerRef, failureReason));
        }

        public Task<PaymentAttemptResult> ReconcilePaymentAsync(Guid paymentId, CancellationToken ct = default) =>
            Task.FromResult(new PaymentAttemptResult(paymentId, "Succeeded", "REC-OK", null));
    }

    private sealed class TimeoutGatewayClient : IPaymentGatewayClient
    {
        public Task<GatewayChargeResult> ChargeAsync(Guid orderId, decimal amount, string currency, string idempotencyKey, CancellationToken ct = default) =>
            throw new TimeoutException("Gateway timed out.");

        public Task<GatewayChargeResult> RefundAsync(string providerReference, decimal amount, string currency, CancellationToken ct = default) =>
            Task.FromResult(new GatewayChargeResult(true, "REF-1", null));

        public Task<GatewayChargeResult> GetTransactionStatusAsync(Guid orderId, string idempotencyKey, CancellationToken ct = default) =>
            Task.FromResult(new GatewayChargeResult(true, "REC-1234", null));
    }

    private static OrderDbContext CreateOrderDb() =>
        new(new DbContextOptionsBuilder<OrderDbContext>().UseInMemoryDatabase($"OrderCheckout_{Guid.NewGuid()}").Options);

    private static PaymentDbContext CreatePaymentDb() =>
        new(new DbContextOptionsBuilder<PaymentDbContext>().UseInMemoryDatabase($"PaymentCheckout_{Guid.NewGuid()}").Options);

    [Fact]
    public async Task SubmitCheckout_WhenPaymentSucceeds_ShouldConfirmOrderAndClearCart()
    {
        await using var db = CreateOrderDb();
        var repo = new OrderRepository(db);
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        // Cart has stale price 10m; Product Catalog has authoritative price 250m
        var cartClient = new StubCartClient(new CartSnapshot(
            Guid.NewGuid(), customerId, "Active", "USD", 0m, DateTime.UtcNow.AddDays(1),
            [new CartItemSnapshot(productId, "AegisKeys", 10m, "USD", 2)]));
        var productClient = new StubProductClient([new ProductSnapshot(productId, "AegisKeys", 250m, "USD", true, true)]);
        var inventoryClient = new StubInventoryClient(availableStock: 10, reserveSucceeds: true);
        var paymentClient = new StubPaymentClient("Succeeded", "SIM-999");

        var handler = new SubmitCheckoutCommandHandler(
            repo, db, cartClient, productClient, inventoryClient, paymentClient, TimeProvider.System);

        var result = await handler.Handle(
            new SubmitCheckoutCommand(
                customerId,
                new DeliveryAddressDto("Nagarajan", "n@aegispay.dev", "100 Main", "Chennai", "600001", "India"),
                "idem-checkout-1"),
            CancellationToken.None);

        Assert.Equal("Confirmed", result.OrderStatus);
        Assert.Equal(500m, result.TotalAmount);
        Assert.True(inventoryClient.ReservedCalled);
        Assert.False(inventoryClient.ReleasedCalled);
        Assert.True(cartClient.Cleared);
    }

    [Fact]
    public async Task SubmitCheckout_DuplicateIdempotencyKey_ShouldNotCreateDuplicateOrderOrPayment()
    {
        await using var db = CreateOrderDb();
        var repo = new OrderRepository(db);
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var cartClient = new StubCartClient(new CartSnapshot(
            Guid.NewGuid(), customerId, "Active", "USD", 0m, DateTime.UtcNow.AddDays(1),
            [new CartItemSnapshot(productId, "Token", 59m, "USD", 1)]));
        var productClient = new StubProductClient([new ProductSnapshot(productId, "Token", 59m, "USD", true, true)]);
        var inventoryClient = new StubInventoryClient(10, true);
        var paymentClient = new StubPaymentClient("Succeeded", "SIM-1");

        var handler = new SubmitCheckoutCommandHandler(
            repo, db, cartClient, productClient, inventoryClient, paymentClient, TimeProvider.System);

        var address = new DeliveryAddressDto("Nagarajan", "n@aegispay.dev", "100 Main", "Chennai", "600001", "India");
        var first = await handler.Handle(new SubmitCheckoutCommand(customerId, address, "idem-dup-1"), CancellationToken.None);
        var second = await handler.Handle(new SubmitCheckoutCommand(customerId, address, "idem-dup-1"), CancellationToken.None);

        Assert.Equal(first.OrderId, second.OrderId);
        Assert.Equal(1, paymentClient.ChargeCalls);
    }

    [Fact]
    public async Task SubmitCheckout_WhenPaymentFails_ShouldReleaseInventoryAndFailOrder()
    {
        await using var db = CreateOrderDb();
        var repo = new OrderRepository(db);
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var cartClient = new StubCartClient(new CartSnapshot(
            Guid.NewGuid(), customerId, "Active", "USD", 0m, DateTime.UtcNow.AddDays(1),
            [new CartItemSnapshot(productId, "Monitor", 549m, "USD", 1)]));
        var productClient = new StubProductClient([new ProductSnapshot(productId, "Monitor", 549m, "USD", true, true)]);
        var inventoryClient = new StubInventoryClient(10, true);
        var paymentClient = new StubPaymentClient("Failed", null, "Card declined");

        var handler = new SubmitCheckoutCommandHandler(
            repo, db, cartClient, productClient, inventoryClient, paymentClient, TimeProvider.System);

        var result = await handler.Handle(
            new SubmitCheckoutCommand(
                customerId,
                new DeliveryAddressDto("Nagarajan", "n@aegispay.dev", "100 Main", "Chennai", "600001", "India"),
                "idem-fail-1"),
            CancellationToken.None);

        Assert.Equal("Failed", result.OrderStatus);
        Assert.True(inventoryClient.ReservedCalled);
        Assert.True(inventoryClient.ReleasedCalled);
        Assert.False(cartClient.Cleared);
    }

    private sealed class InMemoryPaymentRepository : IPaymentRepository
    {
        private readonly List<PaymentTransaction> _items = [];
        public Task AddAsync(PaymentTransaction payment, CancellationToken ct = default)
        {
            _items.Add(payment);
            return Task.CompletedTask;
        }
        public Task<PaymentTransaction?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(_items.FirstOrDefault(p => p.Id == id));
        public Task<PaymentTransaction?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken ct = default) =>
            Task.FromResult(_items.FirstOrDefault(p => p.IdempotencyKey == idempotencyKey));
    }

    [Fact]
    public async Task PaymentTimeout_ShouldMarkPendingReconciliation_AndReconcileBeforeRetry()
    {
        var repo = new InMemoryPaymentRepository();
        var uow = CreatePaymentDb();
        var gateway = new TimeoutGatewayClient();

        var processHandler = new ProcessPaymentCommandHandler(repo, uow, gateway, TimeProvider.System);
        var timedOut = await processHandler.Handle(
            new ProcessPaymentCommand(Guid.NewGuid(), Guid.NewGuid(), 100m, "USD", "idem-timeout-1"),
            CancellationToken.None);

        Assert.Equal(PaymentStatus.UnknownPendingReconciliation.ToString(), timedOut.Status);

        var reconcileHandler = new ReconcilePaymentCommandHandler(repo, gateway, uow, TimeProvider.System);
        var reconciled = await reconcileHandler.Handle(new ReconcilePaymentCommand(timedOut.Id), CancellationToken.None);

        Assert.Equal(PaymentStatus.Succeeded.ToString(), reconciled.Status);
        Assert.Equal("REC-1234", reconciled.ProviderReference);
    }

    [Fact]
    public async Task ValidateCheckout_ExpiredCartAndInsufficientStock_ShouldReturnInvalidWithErrors()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var cartClient = new StubCartClient(new CartSnapshot(
            Guid.NewGuid(), customerId, "Active", "USD", 0m, DateTime.UtcNow.AddMinutes(-5),
            [new CartItemSnapshot(productId, "Laptop", 100m, "USD", 5)]));
        var productClient = new StubProductClient([new ProductSnapshot(productId, "Laptop", 1499m, "USD", true, true)]);
        var inventoryClient = new StubInventoryClient(availableStock: 2);

        var handler = new ValidateCheckoutCommandHandler(
            cartClient, productClient, inventoryClient, TimeProvider.System);

        var result = await handler.Handle(new ValidateCheckoutCommand(customerId), CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Contains(result.ValidationErrors, e => e.Contains("expired", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(result.ValidationErrors, e => e.Contains("Insufficient stock", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(7495m, result.FinalAmount);
    }

    [Fact]
    public async Task RetryCheckoutPayment_AfterFailure_ShouldConfirmOrderAndClearCart()
    {
        await using var db = CreateOrderDb();
        var repo = new OrderRepository(db);
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var order = Order.Domain.Order.CreatePendingPayment(
            customerId,
            "USD",
            [(productId, "Token", 59m, 1)],
            "idem-orig-1",
            "Chennai",
            DateTime.UtcNow);
        order.MarkFailed("Initial card decline");
        await repo.AddAsync(order);
        await db.SaveChangesAsync();

        var cartClient = new StubCartClient(null);
        var inventoryClient = new StubInventoryClient(availableStock: 5, reserveSucceeds: true);
        var paymentClient = new StubPaymentClient("Succeeded", "SIM-RETRY-1");

        var handler = new RetryCheckoutPaymentCommandHandler(
            repo, db, cartClient, inventoryClient, paymentClient);

        var result = await handler.Handle(
            new RetryCheckoutPaymentCommand(order.Id, customerId, "idem-retry-1"),
            CancellationToken.None);

        Assert.Equal("Confirmed", result.OrderStatus);
        Assert.Equal("SIM-RETRY-1", result.ProviderReference);
        Assert.True(inventoryClient.ReservedCalled);
        Assert.True(cartClient.Cleared);
    }
}
