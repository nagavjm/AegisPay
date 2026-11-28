using System.Net;
using System.Net.Http.Json;
using AegisPay.Cart.Application.Abstractions;

namespace AegisPay.Cart.Infrastructure.Clients;

public sealed class HttpProductCatalogClient(HttpClient httpClient) : IProductCatalogClient
{
    public async Task<CatalogProductSnapshot?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync($"/products/{productId}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CatalogProductSnapshot>(cancellationToken: cancellationToken);
    }
}
