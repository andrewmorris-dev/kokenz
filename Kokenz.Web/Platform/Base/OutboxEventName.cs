using System.Collections.Concurrent;
using System.Reflection;

namespace Kokenz.Web.Platform.Base;

/// <summary>
/// Attribute to define a stable outbox event name and optional aliases.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class OutboxEventAttribute : Attribute
{
    public string Name { get; }
    public string[] Aliases { get; }

    public OutboxEventAttribute(string name, params string[] aliases)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Event name must be provided.", nameof(name));
        }

        Name = name;
        Aliases = aliases ?? Array.Empty<string>();
    }
}

/// <summary>
/// Resolves stable outbox event names for serialization and deserialization.
/// </summary>
public static class OutboxEventName
{
    private static readonly ConcurrentDictionary<Type, string> NameCache = new();
    private static readonly ConcurrentDictionary<Type, IReadOnlyList<string>> NamesCache = new();

    public static string Resolve(Type eventType)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        return NameCache.GetOrAdd(eventType, ResolveInternal);
    }

    public static IReadOnlyList<string> ResolveAll(Type eventType)
    {
        ArgumentNullException.ThrowIfNull(eventType);
        return NamesCache.GetOrAdd(eventType, ResolveAllInternal);
    }

    private static string ResolveInternal(Type eventType)
    {
        var attribute = eventType.GetCustomAttribute<OutboxEventAttribute>();
        if (attribute is not null)
        {
            return attribute.Name;
        }

        return eventType.FullName ?? eventType.Name;
    }

    private static IReadOnlyList<string> ResolveAllInternal(Type eventType)
    {
        var names = new List<string>();
        var attribute = eventType.GetCustomAttribute<OutboxEventAttribute>();

        if (attribute is not null)
        {
            names.Add(attribute.Name);
            foreach (var alias in attribute.Aliases ?? [])
            {
                if (string.IsNullOrWhiteSpace(alias))
                {
                    continue;
                }

                if (!names.Contains(alias, StringComparer.Ordinal))
                {
                    names.Add(alias);
                }
            }
        }

        var fullName = eventType.FullName ?? eventType.Name;
        if (!names.Contains(fullName, StringComparer.Ordinal))
        {
            names.Add(fullName);
        }

        return names;
    }
}
