using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Inventory.Domain;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<ProductStock> ProductStocks => Set<ProductStock>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
