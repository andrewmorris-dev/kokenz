namespace Kokenz.Test.Helpers;

internal sealed class EnvironmentOverrideScope : IDisposable
{
    private static readonly object Sync = new();
    private static int _refCount;
    private static Dictionary<string, string?>? _originalValues;

    private bool _disposed;
    private readonly IReadOnlyDictionary<string, string?> _overrides;

    private EnvironmentOverrideScope(IReadOnlyDictionary<string, string?> overrides)
    {
        _overrides = overrides;
    }

    public static EnvironmentOverrideScope Acquire(IReadOnlyDictionary<string, string?> overrides)
    {
        var scope = new EnvironmentOverrideScope(overrides);

        lock (Sync)
        {
            if (_refCount == 0)
            {
                _originalValues = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
                foreach (var kvp in overrides)
                {
                    _originalValues[kvp.Key] = Environment.GetEnvironmentVariable(kvp.Key);
                }
            }

            foreach (var kvp in overrides)
            {
                Environment.SetEnvironmentVariable(kvp.Key, kvp.Value);
            }

            _refCount++;
        }

        return scope;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (Sync)
        {
            _refCount = Math.Max(0, _refCount - 1);

            if (_refCount == 0 && _originalValues is not null)
            {
                foreach (var kvp in _originalValues)
                {
                    Environment.SetEnvironmentVariable(kvp.Key, kvp.Value);
                }

                _originalValues = null;
            }
        }

        _disposed = true;
    }
}
