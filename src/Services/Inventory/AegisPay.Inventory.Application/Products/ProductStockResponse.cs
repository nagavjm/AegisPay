using AegisPay.Inventory.Domain;

namespace AegisPay.Inventory.Application.Products;

public sealed record ProductStockResponse(
    Guid Id,
    string Sku,
    string Name,
    decimal UnitPrice,
    int AvailableQuantity,
    int ReservedQuantity)
{
    public static ProductStockResponse FromDomain(ProductStock product) => new(
        product.Id,
        product.Sku,
        product.Name,
        product.UnitPrice,
        product.AvailableQuantity,
        product.ReservedQuantity);
}
