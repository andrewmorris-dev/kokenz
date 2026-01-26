namespace Kokenz.Web.Platform.Core.Health;

/// <summary>
/// Common tag names for grouping health checks.
/// </summary>
public static class HealthTags
{
    public const string Live = "live";
    public const string Ready = "ready";
    public const string External = "external";
    public const string Worker = "worker";
    public const string Database = "database";
    public const string Outbox = "outbox";
}
