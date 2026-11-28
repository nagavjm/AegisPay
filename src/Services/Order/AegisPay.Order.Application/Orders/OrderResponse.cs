namespace AegisPay.Order.Application.Orders;

public sealed record OrderItemDto(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    string Status,
    string Currency,
    decimal TotalAmount,
    string? FailureReason,
    DateTime CreatedAtUtc,
    IReadOnlyCollection<OrderItemDto> Items)
{
    public static OrderResponse FromDomain(Domain.Order order) => new(
        order.Id,
        order.CustomerId,
        order.Status.ToString(),
        order.Currency,
        order.TotalAmount,
        order.FailureReason,
        order.CreatedAtUtc,
        order.Items.Select(i => new OrderItemDto(
            i.ProductId,
            i.ProductName,
            i.UnitPrice,
            i.Quantity,
            i.LineTotal)).ToList());
}
