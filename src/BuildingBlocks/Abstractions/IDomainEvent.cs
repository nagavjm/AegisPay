namespace AegisPay.BuildingBlocks.Abstractions;

/// <summary>
/// Marker interface for domain events raised within an aggregate root.
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredOnUtc { get; }
}
