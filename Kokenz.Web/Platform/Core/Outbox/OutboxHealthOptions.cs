namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Configuration for outbox health monitoring.
/// </summary>
public sealed class OutboxHealthOptions
{
    public bool Enabled { get; init; } = true;
    public int MaxBacklog { get; init; } = 200;
    public int MaxOldestMinutes { get; init; } = 15;
    public int MaxDeadCount { get; init; }
    public int MaxDeadMinutes { get; init; }
    public int WorkerStaleMinutes { get; init; }
}
