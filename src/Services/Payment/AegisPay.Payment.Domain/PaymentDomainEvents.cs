using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Payment.Domain;

public sealed record PaymentSucceededDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string Currency,
    string ProviderReference) : IDomainEvent;

public sealed record PaymentFailedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid PaymentId,
    Guid OrderId,
    string Reason) : IDomainEvent;

public sealed record PaymentRefundedDomainEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string Reason) : IDomainEvent;
