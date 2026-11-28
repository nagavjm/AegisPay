namespace AegisPay.Inventory.Domain;

public interface IInventoryRepository
{
    Task AddProductAsync(ProductStock product, CancellationToken cancellationToken = default);
    Task<ProductStock?> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken = default);
    Task<ProductStock?> GetProductByIdReadOnlyAsync(Guid productId, CancellationToken cancellationToken = default);
    Task AddReservationAsync(StockReservation reservation, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StockReservation>> GetReservationsByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
}
