using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Order.Domain;

public sealed record OrderCreatedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid OrderId,
    Guid CustomerId,
    decimal TotalAmount,
    string Currency) : IDomainEvent;

public sealed record OrderCancelledDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid OrderId,
    string Reason) : IDomainEvent;

public sealed record OrderConfirmedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid OrderId,
    Guid CustomerId,
    decimal TotalAmount,
    string Currency) : IDomainEvent;
