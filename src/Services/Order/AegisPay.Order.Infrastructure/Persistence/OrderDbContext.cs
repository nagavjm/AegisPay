using AegisPay.BuildingBlocks.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Order.Infrastructure.Persistence;

/// <summary>
/// Order microservice DbContext (Database-per-Microservice boundary).
/// </summary>
public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options)
    : DbContext(options), IUnitOfWork
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
