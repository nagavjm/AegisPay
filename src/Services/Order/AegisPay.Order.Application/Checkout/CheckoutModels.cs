namespace AegisPay.Order.Application.Checkout;

public sealed record DeliveryAddressDto(
    string FullName,
    string Email,
    string Street,
    string City,
    string PostalCode,
    string Country)
{
    public string ToFormattedString() => $"{FullName} ({Email}) - {Street}, {City} {PostalCode}, {Country}";
}

public sealed record CheckoutValidatedItem(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    string Currency,
    int Quantity,
    decimal LineTotal,
    bool IsAvailable,
    int AvailableStock);

public sealed record CheckoutValidationResponse(
    Guid CartId,
    Guid CustomerId,
    bool IsValid,
    IReadOnlyList<string> ValidationErrors,
    string Currency,
    decimal Subtotal,
    decimal DiscountAmount,
    decimal FinalAmount,
    IReadOnlyList<CheckoutValidatedItem> Items);

public sealed record SubmitCheckoutResponse(
    Guid OrderId,
    string OrderStatus,
    Guid? PaymentId,
    string? PaymentStatus,
    string? ProviderReference,
    string? FailureReason,
    string Currency,
    decimal TotalAmount);
