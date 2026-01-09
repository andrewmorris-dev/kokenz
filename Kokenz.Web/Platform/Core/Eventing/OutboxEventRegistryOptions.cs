using System.Reflection;

namespace Kokenz.Web.Platform.Core.Eventing;

/// <summary>
/// Configuration for stable outbox event naming enforcement.
/// </summary>
public sealed class OutboxEventRegistryOptions
{
    public bool RequireAttribute { get; init; } = true;
    public string[] EnforceAssemblyPrefixes { get; init; } = new[] { "Kokenz.Web", "Kokenz.Shared" };

    public bool ShouldEnforce(Assembly assembly)
    {
        if (!RequireAttribute)
        {
            return false;
        }

        var name = assembly.GetName().Name ?? string.Empty;
        if (EnforceAssemblyPrefixes is null || EnforceAssemblyPrefixes.Length == 0)
        {
            return true;
        }
        return EnforceAssemblyPrefixes.Any(prefix =>
            !string.IsNullOrWhiteSpace(prefix) &&
            name.StartsWith(prefix, StringComparison.Ordinal));
    }
}
