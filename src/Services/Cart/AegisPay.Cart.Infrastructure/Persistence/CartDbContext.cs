using AegisPay.BuildingBlocks.Abstractions;
using AegisPay.Cart.Domain;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Cart.Infrastructure.Persistence;

public sealed class CartDbContext(DbContextOptions<CartDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Domain.Cart> Carts => Set<Domain.Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CartDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
