namespace AegisPay.Cart.Application.Carts;

public sealed record CartItemResponse(
    Guid CartItemId,
    Guid ProductId,
    string ProductName,
    string ImageUrl,
    decimal UnitPrice,
    string Currency,
    int Quantity,
    decimal LineTotal,
    DateTime AddedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CartResponse(
    Guid CartId,
    Guid CustomerId,
    string Status,
    string Currency,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc,
    DateTime ExpiresAtUtc,
    IReadOnlyList<CartItemResponse> Items)
{
    public static CartResponse FromDomain(Domain.Cart cart) =>
        new(
            cart.Id,
            cart.CustomerId,
            cart.Status.ToString(),
            cart.Currency,
            cart.Subtotal,
            cart.DiscountAmount,
            cart.TotalAmount,
            cart.CreatedAtUtc,
            cart.UpdatedAtUtc,
            cart.ExpiresAtUtc,
            cart.Items.Select(i => new CartItemResponse(
                i.Id,
                i.ProductId,
                i.ProductName,
                i.ImageUrl,
                i.UnitPrice,
                i.Currency,
                i.Quantity,
                i.LineTotal,
                i.AddedAtUtc,
                i.UpdatedAtUtc)).ToList());
}
