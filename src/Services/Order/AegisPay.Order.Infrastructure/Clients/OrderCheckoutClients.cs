using System.Net;
using System.Net.Http.Json;
using AegisPay.Order.Application.Abstractions;

namespace AegisPay.Order.Infrastructure.Clients;

internal sealed class HttpCartServiceClient(HttpClient httpClient) : ICartServiceClient
{
    public async Task<CartSnapshot?> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync($"/cart?customerId={customerId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CartSnapshot>(cancellationToken: cancellationToken);
    }

    public async Task ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.DeleteAsync($"/cart?customerId={customerId}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

internal sealed class HttpProductCatalogClient(HttpClient httpClient) : IProductCatalogClient
{
    public async Task<IReadOnlyList<ProductSnapshot>> GetProductsByIdsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("/products/batch", new { ids = productIds }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ProductSnapshot>>(cancellationToken: cancellationToken) ?? [];
    }
}

internal sealed class HttpInventoryServiceClient(HttpClient httpClient) : IInventoryServiceClient
{
    public async Task<InventoryAvailabilitySnapshot?> GetAvailabilityAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync($"/inventory/products/{productId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<InventoryAvailabilitySnapshot>(cancellationToken: cancellationToken);
    }

    public async Task<bool> ReserveAsync(Guid orderId, Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(
            "/inventory/reservations",
            new { orderId, productId, quantity },
            cancellationToken);
        return response.IsSuccessStatusCode;
    }

    public async Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsync($"/inventory/reservations/{orderId}/release", null, cancellationToken);
        // Ignore 400 if nothing was reserved for this order
        if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.BadRequest)
        {
            response.EnsureSuccessStatusCode();
        }
    }
}

internal sealed class HttpPaymentServiceClient(HttpClient httpClient) : IPaymentServiceClient
{
    private sealed record PaymentApiDto(Guid Id, string Status, string? ProviderReference, string? FailureReason);

    public async Task<PaymentAttemptResult> ProcessPaymentAsync(
        Guid orderId,
        Guid customerId,
        decimal amount,
        string currency,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/payments")
        {
            Content = JsonContent.Create(new { orderId, customerId, amount, currency })
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        var dto = (await response.Content.ReadFromJsonAsync<PaymentApiDto>(cancellationToken: cancellationToken))!;
        return new PaymentAttemptResult(dto.Id, dto.Status, dto.ProviderReference, dto.FailureReason);
    }

    public async Task<PaymentAttemptResult> ReconcilePaymentAsync(Guid paymentId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsync($"/payments/{paymentId}/reconcile", null, cancellationToken);
        response.EnsureSuccessStatusCode();
        var dto = (await response.Content.ReadFromJsonAsync<PaymentApiDto>(cancellationToken: cancellationToken))!;
        return new PaymentAttemptResult(dto.Id, dto.Status, dto.ProviderReference, dto.FailureReason);
    }
}
