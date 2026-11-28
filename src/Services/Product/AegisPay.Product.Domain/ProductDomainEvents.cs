using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Product.Domain;

public sealed record ProductCreatedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid ProductId,
    string Sku,
    string Name,
    decimal Price) : IDomainEvent;

public sealed record ProductUpdatedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid ProductId,
    decimal Price) : IDomainEvent;

public sealed record ProductActivationChangedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid ProductId,
    bool IsActive) : IDomainEvent;
