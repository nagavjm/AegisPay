using AegisPay.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Inventory.Infrastructure.Persistence;

internal sealed class InventoryRepository(InventoryDbContext dbContext) : IInventoryRepository
{
    public async Task AddProductAsync(ProductStock product, CancellationToken cancellationToken = default)
    {
        await dbContext.ProductStocks.AddAsync(product, cancellationToken);
    }

    public Task<ProductStock?> GetProductByIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        return dbContext.ProductStocks.FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
    }

    public Task<ProductStock?> GetProductByIdReadOnlyAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        return dbContext.ProductStocks.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, cancellationToken);
    }

    public async Task AddReservationAsync(StockReservation reservation, CancellationToken cancellationToken = default)
    {
        await dbContext.StockReservations.AddAsync(reservation, cancellationToken);
    }

    public async Task<IReadOnlyList<StockReservation>> GetReservationsByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await dbContext.StockReservations
            .Where(r => r.OrderId == orderId)
            .ToListAsync(cancellationToken);
    }
}
