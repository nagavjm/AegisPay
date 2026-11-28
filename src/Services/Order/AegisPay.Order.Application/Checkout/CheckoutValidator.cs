using AegisPay.Order.Application.Abstractions;

namespace AegisPay.Order.Application.Checkout;

internal static class CheckoutValidator
{
    public static async Task<CheckoutValidationResponse> ValidateAsync(
        Guid customerId,
        ICartServiceClient cartClient,
        IProductCatalogClient productClient,
        IInventoryServiceClient inventoryClient,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        var cart = await cartClient.GetCartAsync(customerId, cancellationToken);
        if (cart is null)
        {
            return new CheckoutValidationResponse(
                Guid.Empty, customerId, false, ["Active cart not found."], "USD", 0m, 0m, 0m, []);
        }

        if (cart.CustomerId != customerId)
        {
            errors.Add("Cart does not belong to the authenticated customer.");
        }

        if (!string.Equals(cart.Status, "Active", StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"Cart is not active (status: {cart.Status}).");
        }

        if (timeProvider.GetUtcNow().UtcDateTime >= cart.ExpiresAtUtc)
        {
            errors.Add("Cart has expired.");
        }

        if (cart.Items.Count == 0)
        {
            errors.Add("Cart is empty.");
            return new CheckoutValidationResponse(
                cart.CartId, customerId, false, errors, cart.Currency, 0m, 0m, 0m, []);
        }

        var productIds = cart.Items.Select(i => i.ProductId).Distinct().ToList();
        var catalogProducts = (await productClient.GetProductsByIdsAsync(productIds, cancellationToken))
            .ToDictionary(p => p.Id);

        var validatedItems = new List<CheckoutValidatedItem>();
        foreach (var item in cart.Items)
        {
            if (item.Quantity <= 0)
            {
                errors.Add($"Invalid quantity for product {item.ProductId}.");
                continue;
            }

            if (!catalogProducts.TryGetValue(item.ProductId, out var product))
            {
                errors.Add($"Product '{item.ProductName}' no longer exists.");
                continue;
            }

            if (!product.IsActive || !product.IsAvailable)
            {
                errors.Add($"Product '{product.Name}' is currently unavailable.");
            }

            var stock = await inventoryClient.GetAvailabilityAsync(item.ProductId, cancellationToken);
            var availableQty = stock?.AvailableQuantity ?? int.MaxValue;
            if (stock is not null && stock.AvailableQuantity < item.Quantity)
            {
                errors.Add($"Insufficient stock for '{product.Name}'. Available: {stock.AvailableQuantity}, Requested: {item.Quantity}.");
            }

            var lineTotal = product.Price * item.Quantity;
            validatedItems.Add(new CheckoutValidatedItem(
                product.Id,
                product.Name,
                product.Price,
                product.Currency,
                item.Quantity,
                lineTotal,
                product.IsActive && product.IsAvailable && (stock is null || stock.AvailableQuantity >= item.Quantity),
                availableQty));
        }

        var subtotal = validatedItems.Sum(i => i.LineTotal);
        var discount = Math.Min(cart.DiscountAmount, subtotal);
        var finalAmount = Math.Max(0m, subtotal - discount);
        var currency = validatedItems.FirstOrDefault()?.Currency ?? cart.Currency;

        return new CheckoutValidationResponse(
            cart.CartId,
            customerId,
            errors.Count == 0,
            errors,
            currency,
            subtotal,
            discount,
            finalAmount,
            validatedItems);
    }
}
