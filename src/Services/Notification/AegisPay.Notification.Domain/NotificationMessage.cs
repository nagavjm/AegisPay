using AegisPay.BuildingBlocks.Abstractions;

namespace AegisPay.Notification.Domain;

public sealed class NotificationMessage : AuditableAggregateRoot
{
    private NotificationMessage() { }

    private NotificationMessage(
        Guid id,
        string recipient,
        NotificationChannel channel,
        string subject,
        string body)
        : base(id)
    {
        if (string.IsNullOrWhiteSpace(recipient))
            throw new DomainException("NOTIFICATION_INVALID_RECIPIENT", "Recipient is required.");
        if (string.IsNullOrWhiteSpace(subject))
            throw new DomainException("NOTIFICATION_INVALID_SUBJECT", "Subject is required.");
        if (string.IsNullOrWhiteSpace(body))
            throw new DomainException("NOTIFICATION_INVALID_BODY", "Body is required.");

        Recipient = recipient.Trim();
        Channel = channel;
        Subject = subject.Trim();
        Body = body.Trim();
        Status = NotificationStatus.Pending;
        AttemptCount = 0;
    }

    public string Recipient { get; private set; } = string.Empty;
    public NotificationChannel Channel { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public NotificationStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public string? LastError { get; private set; }
    public DateTime? SentAtUtc { get; private set; }

    public static NotificationMessage Create(
        string recipient,
        NotificationChannel channel,
        string subject,
        string body) =>
        new(Guid.NewGuid(), recipient, channel, subject, body);

    public void MarkSent(DateTime utcNow)
    {
        AttemptCount++;
        Status = NotificationStatus.Sent;
        SentAtUtc = utcNow;
        LastError = null;
    }

    public void RecordFailure(string error, int maxAttempts = 3)
    {
        AttemptCount++;
        LastError = string.IsNullOrWhiteSpace(error) ? "Delivery failed." : error.Trim();

        if (AttemptCount >= maxAttempts)
        {
            Status = NotificationStatus.DeadLettered;
        }
    }
}
