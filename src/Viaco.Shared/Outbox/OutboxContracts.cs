using System.Text.Json;
using Viaco.Shared.Tenancy;

namespace Viaco.Shared.Outbox;

public enum OutboxStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Retryable = 3,
    DeadLetter = 4
}

public sealed record DomainEventEnvelope(
    Guid EventId,
    Guid TenantId,
    string EventType,
    string PayloadJson,
    string IdempotencyKey,
    DateTimeOffset OccurredAtUtc)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static DomainEventEnvelope Create<TPayload>(
        Guid tenantId,
        string eventType,
        TPayload payload,
        string? idempotencyKey = null,
        DateTimeOffset? occurredAtUtc = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("TenantId must be non-empty.", nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(eventType))
        {
            throw new ArgumentException("EventType must be non-empty.", nameof(eventType));
        }

        var eventId = Guid.NewGuid();
        var payloadJson = payload is string raw ? raw : JsonSerializer.Serialize(payload, SerializerOptions);

        return new DomainEventEnvelope(
            EventId: eventId,
            TenantId: tenantId,
            EventType: eventType.Trim(),
            PayloadJson: payloadJson,
            IdempotencyKey: string.IsNullOrWhiteSpace(idempotencyKey) ? eventId.ToString() : idempotencyKey.Trim(),
            OccurredAtUtc: occurredAtUtc ?? DateTimeOffset.UtcNow);
    }
}

public sealed class OutboxMessage : ITenantEntity
{
    private OutboxMessage()
    {
        EventType = string.Empty;
        PayloadJson = string.Empty;
        IdempotencyKey = string.Empty;
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string EventType { get; private set; }
    public string PayloadJson { get; private set; }
    public string IdempotencyKey { get; private set; }
    public OutboxStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset NextRetryAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public DateTimeOffset? DeadLetteredAtUtc { get; private set; }
    public string? LastError { get; private set; }

    public static OutboxMessage FromEnvelope(DomainEventEnvelope envelope, DateTimeOffset? now = null)
    {
        var timestamp = now ?? envelope.OccurredAtUtc;
        return new OutboxMessage
        {
            Id = envelope.EventId,
            TenantId = envelope.TenantId,
            EventType = envelope.EventType,
            PayloadJson = envelope.PayloadJson,
            IdempotencyKey = envelope.IdempotencyKey,
            Status = OutboxStatus.Pending,
            AttemptCount = 0,
            CreatedAtUtc = timestamp,
            NextRetryAtUtc = timestamp
        };
    }

    public void MarkCompleted(DateTimeOffset completedAtUtc)
    {
        Status = OutboxStatus.Completed;
        ProcessedAtUtc = completedAtUtc;
        LastError = null;
    }

    public void RecordFailure(string error, DateTimeOffset now, int maxAttempts)
    {
        AttemptCount++;
        LastError = error;

        if (AttemptCount >= maxAttempts)
        {
            Status = OutboxStatus.DeadLetter;
            DeadLetteredAtUtc = now;
            return;
        }

        Status = OutboxStatus.Retryable;
        var backoffSeconds = Math.Pow(2, AttemptCount);
        NextRetryAtUtc = now.AddSeconds(backoffSeconds);
    }

    public void RequeueForTest()
    {
        Status = OutboxStatus.Pending;
        ProcessedAtUtc = null;
        NextRetryAtUtc = DateTimeOffset.UtcNow.AddSeconds(-1);
    }
}

public sealed class ProcessedOutboxMessage
{
    private ProcessedOutboxMessage()
    {
        ConsumerName = string.Empty;
    }

    public ProcessedOutboxMessage(Guid messageId, string consumerName, DateTimeOffset processedAtUtc)
    {
        MessageId = messageId;
        ConsumerName = consumerName;
        ProcessedAtUtc = processedAtUtc;
    }

    public Guid MessageId { get; private set; }
    public string ConsumerName { get; private set; }
    public DateTimeOffset ProcessedAtUtc { get; private set; }
}

public interface IOutboxPublisher
{
    Task EnqueueAsync(DomainEventEnvelope envelope, CancellationToken cancellationToken = default);
}

public interface IOutboxConsumer
{
    string ConsumerName { get; }
    IReadOnlyCollection<string> SubscribedEventTypes { get; }
    Task HandleAsync(OutboxMessage message, CancellationToken cancellationToken);
}
