using AegisPay.BuildingBlocks.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AegisPay.Order.Infrastructure.Persistence;

/// <summary>
/// EF Core SaveChangesInterceptor that stamps CreatedAtUtc and UpdatedAtUtc using TimeProvider.
/// </summary>
public sealed class AuditingInterceptor(TimeProvider timeProvider) : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            ApplyAuditTimestamps(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (eventData.Context is not null)
        {
            ApplyAuditTimestamps(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    private void ApplyAuditTimestamps(DbContext context)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in context.ChangeTracker.Entries<AuditableAggregateRoot>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.SetCreatedAudit(utcNow);
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.SetUpdatedAudit(utcNow);
            }
        }
    }
}
