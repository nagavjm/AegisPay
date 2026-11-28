using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Inventory.Domain;

public sealed record InventoryReservedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid OrderId,
    Guid ProductId,
    int Quantity) : IDomainEvent;

public sealed record InventoryReleasedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid OrderId,
    Guid ProductId,
    int Quantity) : IDomainEvent;

public sealed record InventoryReservationFailedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid OrderId,
    Guid ProductId,
    string Reason) : IDomainEvent;
