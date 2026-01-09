namespace Kokenz.Web.Platform.Core.Data.Entities;

/// <summary>
/// Represents a message persisted to the outbox for asynchronous processing.
/// </summary>
public sealed class OutboxMessage
{
    public long Id { get; set; }
    public string MessageType { get; private init; } = null!;
    public string PayloadJson { get; private init; } = null!;
    public string? HeadersJson { get; private init; }
    public OutboxStatus Status { get; private set; } = OutboxStatus.Pending;
    public int AttemptCount { get; private set; }
    public DateTimeOffset NextAttemptOn { get; private set; }
    public string? LockId { get; private set; }
    public DateTimeOffset? UnlockedOn { get; private set; }
    public DateTimeOffset CreatedOn { get; private init; }
    public DateTimeOffset LastModifiedOn { get; private set; }
    public DateTimeOffset? ProcessedOn { get; private set; }
    public string? LastError { get; private set; }
    public string? CorrelationId { get; private init; }
    public string? DedupKey { get; private init; }

    public static OutboxMessage Create(
        string messageType,
        string payloadJson,
        string? headersJson,
        string? correlationId,
        string? dedupKey,
        DateTimeOffset? nextAttemptOn = null)
    {
        var now = DateTimeOffset.UtcNow;
        return new OutboxMessage
        {
            MessageType = messageType,
            PayloadJson = payloadJson,
            HeadersJson = headersJson,
            CorrelationId = correlationId,
            DedupKey = dedupKey,
            CreatedOn = now,
            LastModifiedOn = now,
            NextAttemptOn = nextAttemptOn ?? now
        };
    }

    public void MarkProcessing(string lockId, DateTimeOffset unlockedOn)
    {
        Status = OutboxStatus.Processing;
        LockId = lockId;
        UnlockedOn = unlockedOn;
        AttemptCount++;
        LastModifiedOn = DateTimeOffset.UtcNow;
    }

    public void MarkProcessed()
    {
        Status = OutboxStatus.Processed;
        ProcessedOn = DateTimeOffset.UtcNow;
        LockId = null;
        UnlockedOn = null;
        LastModifiedOn = DateTimeOffset.UtcNow;
    }

    public void MarkFailed(string error, DateTimeOffset nextAttemptOn)
    {
        Status = OutboxStatus.Pending;
        LastError = error;
        NextAttemptOn = nextAttemptOn;
        LockId = null;
        UnlockedOn = null;
        LastModifiedOn = DateTimeOffset.UtcNow;
    }

    public void MarkDead(string error)
    {
        Status = OutboxStatus.Dead;
        LastError = error;
        LockId = null;
        UnlockedOn = null;
        LastModifiedOn = DateTimeOffset.UtcNow;
    }
}

public enum OutboxStatus
{
    Pending = 0,
    Processing = 1,
    Processed = 2,
    Dead = 3
}
