using AegisPay.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Inventory.Infrastructure.Persistence;

public static class InventoryDbSeeder
{
    public static async Task SeedAsync(InventoryDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var seedStocks = new[]
        {
            ProductStock.CreateForProduct(
                Guid.Parse("11111111-1111-1111-1111-111111111001"),
                "AEGIS-LAP-001", "AegisBook Pro 14", 1499.00m, 15),
            ProductStock.CreateForProduct(
                Guid.Parse("11111111-1111-1111-1111-111111111002"),
                "AEGIS-AUD-002", "AegisSound ANC Headphones", 299.00m, 8),
            ProductStock.CreateForProduct(
                Guid.Parse("11111111-1111-1111-1111-111111111003"),
                "AEGIS-KEY-003", "AegisKeys Mechanical Keyboard", 149.00m, 25),
            ProductStock.CreateForProduct(
                Guid.Parse("11111111-1111-1111-1111-111111111004"),
                "AEGIS-MON-004", "AegisView 27\" 4K Monitor", 549.00m, 5),
            ProductStock.CreateForProduct(
                Guid.Parse("11111111-1111-1111-1111-111111111005"),
                "AEGIS-DOC-005", "AegisDock Thunderbolt 4", 229.00m, 12),
            ProductStock.CreateForProduct(
                Guid.Parse("11111111-1111-1111-1111-111111111006"),
                "AEGIS-SEC-006", "AegisKey FIDO2 Hardware Token", 59.00m, 9)
        };

        var existingIds = await dbContext.ProductStocks
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var missing = seedStocks.Where(s => !existingIds.Contains(s.Id)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        await dbContext.ProductStocks.AddRangeAsync(missing, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
