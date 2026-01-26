using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data.Entities;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Provides enqueue and processing operations for the outbox.
/// </summary>
public interface IOutboxQueue
{
    /// <summary>
    /// Enqueues the event into the outbox within the current unit of work.
    /// </summary>
    void Enqueue(IOutboxEvent @event, string? dedupKey = null, IReadOnlyDictionary<string, string>? headers = null);

    /// <summary>
    /// Claims a batch of outbox messages for processing.
    /// </summary>
    Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(int batchSize, TimeSpan lockDuration, CancellationToken cancellationToken);

    /// <summary>
    /// Claims a batch of outbox messages for processing, filtered by message type.
    /// </summary>
    Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(
        int batchSize,
        TimeSpan lockDuration,
        IReadOnlyCollection<string>? messageTypes,
        CancellationToken cancellationToken);

    /// <summary>
    /// Marks a message as processed.
    /// </summary>
    Task MarkProcessedAsync(OutboxMessage message, CancellationToken cancellationToken);

    /// <summary>
    /// Extends the lock for a message currently being processed.
    /// </summary>
    Task<bool> ExtendLockAsync(OutboxMessage message, DateTimeOffset unlockedOn, CancellationToken cancellationToken);

    /// <summary>
    /// Marks a message as failed and schedules a retry.
    /// </summary>
    Task MarkFailedAsync(OutboxMessage message, Exception exception, DateTimeOffset nextAttemptOn, CancellationToken cancellationToken);

    /// <summary>
    /// Marks a message as permanently dead.
    /// </summary>
    Task MarkDeadAsync(OutboxMessage message, Exception exception, CancellationToken cancellationToken);
}
