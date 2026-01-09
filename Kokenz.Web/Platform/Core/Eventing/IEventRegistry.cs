using System.Reflection;

namespace Kokenz.Web.Platform.Core.Eventing;

/// <summary>
/// Stores the set of outbox event types that can be resolved at runtime.
/// </summary>
public interface IEventRegistry
{
    /// <summary>
    /// Gets the registered event types keyed by their logical name.
    /// </summary>
    IReadOnlyDictionary<string, Type> Events { get; }

    /// <summary>
    /// Registers an event type under the provided logical name.
    /// </summary>
    bool RegisterEvent(string eventName, Type eventType);

    /// <summary>
    /// Scans the supplied assemblies for outbox event types and registers them with the registry.
    /// </summary>
    void InitializeFromAssemblies(IEnumerable<Assembly> assemblies);

    /// <summary>
    /// Attempts to resolve the provided event name.
    /// </summary>
    bool TryResolve(string eventName, out Type eventType);
}
