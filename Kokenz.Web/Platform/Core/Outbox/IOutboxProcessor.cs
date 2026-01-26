namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Processes pending outbox messages by dispatching integration events.
/// </summary>
public interface IOutboxProcessor
{
    /// <summary>
    /// Claims and processes a batch of outbox messages.
    /// </summary>
    Task<int> ProcessBatchAsync(int batchSize, TimeSpan lockDuration, CancellationToken cancellationToken);

    /// <summary>
    /// Claims and processes a batch of outbox messages, filtered by message type.
    /// </summary>
    Task<int> ProcessBatchAsync(
        int batchSize,
        TimeSpan lockDuration,
        IReadOnlyCollection<string>? messageTypes,
        CancellationToken cancellationToken);
}
