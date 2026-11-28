namespace AegisPay.BuildingBlocks.Contracts;

public static class ServiceBusTopics
{
    public const string Orders = "aegispay-orders";
    public const string Inventory = "aegispay-inventory";
    public const string Payments = "aegispay-payments";
}

public abstract record IntegrationEvent(Guid EventId, DateTime OccurredOnUtc, string CorrelationId);

public sealed record OrderCreatedItemContract(Guid ProductId, int Quantity, decimal UnitPrice);

public sealed record OrderCreatedIntegrationEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    string CorrelationId,
    Guid OrderId,
    Guid CustomerId,
    decimal TotalAmount,
    string Currency,
    IReadOnlyCollection<OrderCreatedItemContract> Items) : IntegrationEvent(EventId, OccurredOnUtc, CorrelationId);

public sealed record OrderCancelledIntegrationEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    string CorrelationId,
    Guid OrderId,
    string Reason) : IntegrationEvent(EventId, OccurredOnUtc, CorrelationId);

public sealed record InventoryReservedIntegrationEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    string CorrelationId,
    Guid OrderId,
    Guid CustomerId,
    decimal TotalAmount,
    string Currency) : IntegrationEvent(EventId, OccurredOnUtc, CorrelationId);

public sealed record InventoryReservationFailedIntegrationEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    string CorrelationId,
    Guid OrderId,
    string Reason) : IntegrationEvent(EventId, OccurredOnUtc, CorrelationId);

public sealed record PaymentSucceededIntegrationEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    string CorrelationId,
    Guid OrderId,
    Guid PaymentId,
    decimal Amount,
    string Currency) : IntegrationEvent(EventId, OccurredOnUtc, CorrelationId);

public sealed record PaymentFailedIntegrationEvent(
    Guid EventId,
    DateTime OccurredOnUtc,
    string CorrelationId,
    Guid OrderId,
    string Reason) : IntegrationEvent(EventId, OccurredOnUtc, CorrelationId);

public interface IEventBusPublisher
{
    Task PublishAsync(
        string topic,
        string eventType,
        string payload,
        Guid messageId,
        string correlationId,
        CancellationToken cancellationToken = default);
}
