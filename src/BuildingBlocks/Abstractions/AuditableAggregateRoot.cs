namespace AegisPay.BuildingBlocks.Abstractions;

/// <summary>
/// Base aggregate root with UTC audit timestamps managed automatically by EF Core interceptors.
/// </summary>
public abstract class AuditableAggregateRoot : AggregateRoot
{
    protected AuditableAggregateRoot(Guid id) : base(id)
    {
    }

    protected AuditableAggregateRoot()
    {
    }

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }

    public void SetCreatedAudit(DateTime utcNow) => CreatedAtUtc = utcNow;
    public void SetUpdatedAudit(DateTime utcNow) => UpdatedAtUtc = utcNow;
}
