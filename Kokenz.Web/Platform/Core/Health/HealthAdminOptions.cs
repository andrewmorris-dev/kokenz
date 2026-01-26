namespace Kokenz.Web.Platform.Core.Health;

/// <summary>
/// Configuration for the admin health endpoint.
/// </summary>
public sealed class HealthAdminOptions
{
    public bool Enabled { get; init; }
    public string Path { get; init; } = "/admin/health";
    public string? Policy { get; init; }
    public bool IncludeExceptionDetails { get; init; }
}
