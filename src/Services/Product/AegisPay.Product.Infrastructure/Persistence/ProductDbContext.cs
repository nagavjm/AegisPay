using AegisPay.BuildingBlocks.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Product.Infrastructure.Persistence;

public sealed class ProductDbContext(DbContextOptions<ProductDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Domain.Product> Products => Set<Domain.Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProductDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
