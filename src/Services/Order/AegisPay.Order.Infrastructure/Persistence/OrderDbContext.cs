using AegisPay.BuildingBlocks.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace AegisPay.Order.Infrastructure.Persistence;

/// <summary>
/// Order microservice DbContext (Database-per-Microservice boundary).
/// </summary>
public sealed class OrderDbContext(DbContextOptions<OrderDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<Domain.Order> Orders => Set<Domain.Order>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrderDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
