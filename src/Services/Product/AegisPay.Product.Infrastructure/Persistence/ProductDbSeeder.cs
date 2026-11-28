using Microsoft.EntityFrameworkCore;

namespace AegisPay.Product.Infrastructure.Persistence;

public static class ProductDbSeeder
{
    public static async Task SeedAsync(ProductDbContext dbContext, TimeProvider timeProvider, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var seedProducts = new[]
        {
            Domain.Product.CreateWithId(
                Guid.Parse("11111111-1111-1111-1111-111111111001"),
                "AEGIS-LAP-001",
                "AegisBook Pro 14",
                "Enterprise developer ultrabook with 32GB RAM, 1TB NVMe SSD, and hardware security module.",
                "Electronics",
                1499.00m,
                "USD",
                "https://placehold.co/600x400/0f172a/38bdf8?text=AegisBook+Pro+14",
                true,
                now),
            Domain.Product.CreateWithId(
                Guid.Parse("11111111-1111-1111-1111-111111111002"),
                "AEGIS-AUD-002",
                "AegisSound ANC Headphones",
                "Studio-grade wireless active noise-cancelling headphones with 40-hour battery life.",
                "Audio",
                299.00m,
                "USD",
                "https://placehold.co/600x400/1e293b/a78bfa?text=AegisSound+ANC",
                true,
                now),
            Domain.Product.CreateWithId(
                Guid.Parse("11111111-1111-1111-1111-111111111003"),
                "AEGIS-KEY-003",
                "AegisKeys Mechanical Keyboard",
                "Hot-swappable low-profile tactile mechanical keyboard with aluminum chassis.",
                "Accessories",
                149.00m,
                "USD",
                "https://placehold.co/600x400/1e293b/34d399?text=AegisKeys+Pro",
                true,
                now),
            Domain.Product.CreateWithId(
                Guid.Parse("11111111-1111-1111-1111-111111111004"),
                "AEGIS-MON-004",
                "AegisView 27\" 4K Monitor",
                "Color-calibrated 27-inch 4K IPS USB-C monitor with 90W power delivery.",
                "Electronics",
                549.00m,
                "USD",
                "https://placehold.co/600x400/0f172a/fbbf24?text=AegisView+4K",
                true,
                now),
            Domain.Product.CreateWithId(
                Guid.Parse("11111111-1111-1111-1111-111111111005"),
                "AEGIS-DOC-005",
                "AegisDock Thunderbolt 4",
                "12-in-1 Thunderbolt 4 workstation dock with dual 4K display support and 2.5GbE.",
                "Accessories",
                229.00m,
                "USD",
                "https://placehold.co/600x400/1e293b/f472b6?text=AegisDock+TB4",
                true,
                now),
            Domain.Product.CreateWithId(
                Guid.Parse("11111111-1111-1111-1111-111111111006"),
                "AEGIS-SEC-006",
                "AegisKey FIDO2 Hardware Token",
                "USB-C and NFC FIDO2 passwordless security key for enterprise SSO.",
                "Security",
                59.00m,
                "USD",
                "https://placehold.co/600x400/0f172a/22d3ee?text=AegisKey+FIDO2",
                true,
                now)
        };

        await dbContext.Products.AddRangeAsync(seedProducts, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
