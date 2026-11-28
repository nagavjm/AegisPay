using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Order.Domain;

namespace AegisPay.UnitTests;

public sealed class OrderDomainTests
{
    [Fact]
    public void Create_ComputesTotalAmount_AndRaisesOrderCreatedEvent()
    {
        var utcNow = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
        var order = Order.Domain.Order.Create(
            Guid.NewGuid(),
            "usd",
            [
                (Guid.NewGuid(), "Keyboard", 100m, 2),
                (Guid.NewGuid(), "Mouse", 50m, 1)
            ],
            utcNow);

        Assert.Equal("USD", order.Currency);
        Assert.Equal(250m, order.TotalAmount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        var evt = Assert.Single(order.DomainEvents);
        Assert.IsType<OrderCreatedDomainEvent>(evt);
    }

    [Fact]
    public void Cancel_PaidOrder_ReturnsFailureResult()
    {
        var utcNow = DateTime.UtcNow;
        var order = Order.Domain.Order.Create(
            Guid.NewGuid(),
            "INR",
            [(Guid.NewGuid(), "Laptop", 50000m, 1)],
            utcNow);

        order.MarkInventoryReserved();
        order.MarkPaid();

        var result = order.Cancel("Customer changed mind", utcNow);

        Assert.True(result.IsFailure);
        Assert.Equal("ORDER_CANNOT_CANCEL", result.Error.Code);
    }

    [Fact]
    public void Create_EmptyItems_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Order.Domain.Order.Create(Guid.NewGuid(), "USD", [], DateTime.UtcNow));
    }
}
