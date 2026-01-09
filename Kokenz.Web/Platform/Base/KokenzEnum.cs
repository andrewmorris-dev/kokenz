using System.Collections.Concurrent;

namespace Kokenz.Web.Platform.Base;

/// <summary>
/// Base type for rich enumerations that behave like enums but support additional metadata and behavior.
/// </summary>
/// <typeparam name="TEnum">Concrete enumeration type deriving from <see cref="KokenzEnum{TEnum}"/>.</typeparam>
public abstract class KokenzEnum<TEnum> where TEnum : KokenzEnum<TEnum>
{
    private static KokenzEnumCache.CacheEntry CacheEntry => KokenzEnumCache.GetEntry<TEnum>();
    private static List<TEnum> Instances => KokenzEnumCache.GetInstances<TEnum>();

    /// <summary>
    /// Gets the canonical name of the enumeration value.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the integral value associated with the enumeration value.
    /// </summary>
    public int Value { get; }

    /// <summary>
    /// Initializes a new enumeration value and registers it in the global instance list.
    /// </summary>
    /// <param name="name">Logical name exposed to consumers.</param>
    /// <param name="value">Numeric identifier for persistence.</param>
    protected KokenzEnum(string name, int value)
    {
        Name = name;
        Value = value;
        Instances.Add(this as TEnum ?? throw new InvalidOperationException("PrefabEnum must be instantiated with a derived type."));
    }

    /// <summary>
    /// Gets all declared enumeration values for <typeparamref name="TEnum"/>.
    /// </summary>
    public static IReadOnlyList<TEnum> List
    {
        get
        {
            EnsureInitialized();
            return Instances;
        }
    }

    /// <summary>
    /// Resolves an enumeration value by its logical name.
    /// </summary>
    /// <param name="name">The name to match.</param>
    /// <returns>The matching enumeration.</returns>
    /// <exception cref="ArgumentException">Thrown when no enumeration value matches the supplied name.</exception>
    public static TEnum FromName(string name) =>
        EnsureInitializedAndResolve(() => Instances.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        ?? throw new ArgumentException($"Invalid name: {name}", nameof(name));

    /// <summary>
    /// Resolves an enumeration value by its integral value.
    /// </summary>
    /// <param name="value">The integer value to match.</param>
    /// <returns>The matching enumeration.</returns>
    /// <exception cref="ArgumentException">Thrown when no enumeration value matches the supplied value.</exception>
    public static TEnum FromValue(int value) =>
        EnsureInitializedAndResolve(() => Instances.FirstOrDefault(x => x.Value == value))
        ?? throw new ArgumentException($"Invalid value: {value}", nameof(value));

    private static TEnum? EnsureInitializedAndResolve(Func<TEnum?> resolver)
    {
        EnsureInitialized();
        return resolver();
    }

    private static void EnsureInitialized()
    {
        if (CacheEntry.Initialized)
        {
            return;
        }

        lock (CacheEntry.InitLock)
        {
            if (CacheEntry.Initialized)
            {
                return;
            }

            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(TEnum).TypeHandle);
            CacheEntry.Initialized = true;
        }
    }
}

internal static class KokenzEnumCache
{
    internal sealed class CacheEntry
    {
        public CacheEntry(object instances)
        {
            Instances = instances;
        }

        public object Instances { get; }
        public object InitLock { get; } = new();
        public bool Initialized;
    }

    private static readonly ConcurrentDictionary<Type, CacheEntry> Cache = new();

    public static CacheEntry GetEntry<TEnum>() where TEnum : KokenzEnum<TEnum> =>
        Cache.GetOrAdd(typeof(TEnum), _ => new CacheEntry(new List<TEnum>()));

    public static List<TEnum> GetInstances<TEnum>() where TEnum : KokenzEnum<TEnum> =>
        (List<TEnum>)GetEntry<TEnum>().Instances;
}
