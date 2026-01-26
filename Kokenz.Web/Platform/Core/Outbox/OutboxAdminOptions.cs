namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Configuration for outbox admin endpoints.
/// </summary>
public sealed class OutboxAdminOptions
{
    public bool Enabled { get; init; }
    public string? Policy { get; init; }
    public int MaxPageSize { get; init; } = 100;
}
