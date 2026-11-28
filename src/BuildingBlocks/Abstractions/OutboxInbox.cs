namespace AegisPay.BuildingBlocks.Abstractions;

/// <summary>
/// Transactional Outbox record persisted in the same SQL transaction as domain state.
/// </summary>
public sealed class OutboxMessage
{
    private OutboxMessage() { }

    public OutboxMessage(Guid id, string topic, string eventType, string payload, string correlationId, DateTime occurredOnUtc)
    {
        Id = id;
        Topic = topic;
        EventType = eventType;
        Payload = payload;
        CorrelationId = correlationId;
        OccurredOnUtc = occurredOnUtc;
    }

    public Guid Id { get; private set; }
    public string Topic { get; private set; } = string.Empty;
    public string EventType { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public string CorrelationId { get; private set; } = string.Empty;
    public DateTime OccurredOnUtc { get; private set; }
    public DateTime? ProcessedOnUtc { get; private set; }
    public int RetryCount { get; private set; }
    public string? Error { get; private set; }

    public void MarkProcessed(DateTime utcNow)
    {
        ProcessedOnUtc = utcNow;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        RetryCount++;
        Error = string.IsNullOrWhiteSpace(error) ? "Publish failed." : error.Trim();
    }
}

/// <summary>
/// Inbox deduplication record to guarantee idempotent message consumption.
/// </summary>
public sealed class InboxMessage
{
    private InboxMessage() { }

    public InboxMessage(Guid messageId, string consumer, DateTime processedOnUtc)
    {
        MessageId = messageId;
        Consumer = consumer;
        ProcessedOnUtc = processedOnUtc;
    }

    public Guid MessageId { get; private set; }
    public string Consumer { get; private set; } = string.Empty;
    public DateTime ProcessedOnUtc { get; private set; }
}
