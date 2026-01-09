using System.Collections.ObjectModel;
using System.Reflection;
using Kokenz.Web.Platform.Base;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Eventing;

/// <summary>
/// Registry of outbox event types to support safe deserialization.
/// </summary>
public sealed class EventRegistry(ILogger<EventRegistry> logger, IOptions<OutboxEventRegistryOptions>? optionsAccessor = null) : IEventRegistry
{
    private readonly Dictionary<string, Type> _events = new(StringComparer.Ordinal);
    private readonly object _lock = new();
    private bool _initialized;
    private readonly OutboxEventRegistryOptions _options = optionsAccessor?.Value ?? new OutboxEventRegistryOptions();

    public IReadOnlyDictionary<string, Type> Events => new ReadOnlyDictionary<string, Type>(_events);

    public bool RegisterEvent(string eventName, Type eventType)
    {
        if (string.IsNullOrWhiteSpace(eventName))
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning("Attempted to register event with null or empty name.");
            }
            return false;
        }

        if (!_events.TryAdd(eventName, eventType))
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning("Event with name '{EventName}' is already registered.", eventName);
            }
            return false;
        }

        return true;
    }

    public void InitializeFromAssemblies(IEnumerable<Assembly> assemblies)
    {
        foreach (var assembly in assemblies)
        {
            RegisterAssemblyEvents(assembly);
        }
    }

    public bool TryResolve(string eventName, out Type eventType)
    {
        EnsureInitialized();
        return _events.TryGetValue(eventName, out eventType!);
    }

    private void EnsureInitialized()
    {
        if (_initialized)
        {
            return;
        }

        lock (_lock)
        {
            if (_initialized)
            {
                return;
            }

            InitializeFromAssemblies(AppDomain.CurrentDomain.GetAssemblies());
            _initialized = true;
        }
    }

    private void RegisterAssemblyEvents(Assembly assembly)
    {
        var enforceAttribute = _options.ShouldEnforce(assembly);

        foreach (var type in GetLoadableTypes(assembly))
        {
            if (!IsOutboxEventType(type))
            {
                continue;
            }

            EnsureStableName(type, enforceAttribute);
            RegisterType(type);
        }
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null).Cast<Type>();
        }
    }

    private static bool IsOutboxEventType(Type type)
    {
        if (type.IsAbstract || type.IsInterface)
        {
            return false;
        }

        return typeof(IOutboxEvent).IsAssignableFrom(type);
    }

    private static void EnsureStableName(Type type, bool enforceAttribute)
    {
        if (!enforceAttribute)
        {
            return;
        }

        if (type.GetCustomAttribute<OutboxEventAttribute>() is not null)
        {
            return;
        }

        throw new InvalidOperationException($"Outbox event '{type.FullName ?? type.Name}' must declare [{nameof(OutboxEventAttribute)}].");
    }

    private void RegisterType(Type type)
    {
        foreach (var eventName in OutboxEventName.ResolveAll(type))
        {
            RegisterEvent(eventName, type);
        }
    }
}
