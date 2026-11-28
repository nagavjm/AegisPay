using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Cart.Domain;

public sealed record CartItemAddedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid CartId,
    Guid CustomerId,
    Guid ProductId,
    int Quantity) : IDomainEvent;

public sealed record CartClearedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid CartId,
    Guid CustomerId) : IDomainEvent;
