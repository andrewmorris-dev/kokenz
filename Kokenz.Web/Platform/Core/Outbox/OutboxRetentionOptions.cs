namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Configuration for outbox retention cleanup.
/// </summary>
public sealed class OutboxRetentionOptions
{
    public bool Enabled { get; init; }
    public int ProcessedRetentionDays { get; init; } = 14;
    public int DeadRetentionDays { get; init; } = 30;
    public int BatchSize { get; init; } = 500;
    public int MaxBatchesPerRun { get; init; } = 5;
    public int PollMinutes { get; init; } = 60;
}
