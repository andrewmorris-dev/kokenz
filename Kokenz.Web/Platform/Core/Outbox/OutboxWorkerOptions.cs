namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Configuration for the outbox background worker.
/// </summary>
public sealed class OutboxWorkerOptions
{
    public bool Enabled { get; init; } = true;
    public int WorkerCount { get; init; } = 1;
    public int BatchSize { get; init; } = 50;
    public int PollSeconds { get; init; } = 5;
    public int LockSeconds { get; init; } = 30;
    public int MaxAttempts { get; init; } = 5;
    public int RetryBaseSeconds { get; init; } = 5;
    public int RetryMaxSeconds { get; init; } = 3600;
    public int RetryJitterSeconds { get; init; } = 2;
}
