using System.Collections.Generic;
using System.Threading;
using Microsoft.JSInterop;

namespace Kokenz.Test.Helpers;

internal sealed class ThrowingJsRuntime : IJSRuntime
{
    private readonly Exception _exception;

    public ThrowingJsRuntime(Exception exception)
    {
        _exception = exception;
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        return InvokeAsync<TValue>(identifier, CancellationToken.None, args);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        return ValueTask.FromException<TValue>(_exception);
    }
}

internal sealed class StubJsRuntime : IJSRuntime
{
    private readonly IJSObjectReference _module;

    public StubJsRuntime(IJSObjectReference module)
    {
        _module = module;
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        return InvokeAsync<TValue>(identifier, CancellationToken.None, args);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        if (identifier == "import" && typeof(TValue) == typeof(IJSObjectReference))
        {
            return new ValueTask<TValue>((TValue)_module);
        }

        return ValueTask.FromException<TValue>(
            new InvalidOperationException($"Unexpected JS runtime call '{identifier}'."));
    }
}

internal sealed class StubJsModule : IJSObjectReference
{
    private readonly Dictionary<string, Func<object?[]?, object?>> _handlers = new();
    private readonly Dictionary<string, Exception> _exceptions = new();
    private readonly Dictionary<string, int> _callCounts = new();
    private Exception? _disposeException;

    public void SetResult<T>(string identifier, T result)
    {
        _handlers[identifier] = _ => result!;
    }

    public void SetException(string identifier, Exception exception)
    {
        _exceptions[identifier] = exception;
    }

    public void SetDisposeException(Exception exception)
    {
        _disposeException = exception;
    }

    public int CallCount(string identifier)
    {
        return _callCounts.TryGetValue(identifier, out var count) ? count : 0;
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
    {
        return InvokeAsync<TValue>(identifier, CancellationToken.None, args);
    }

    public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
    {
        _callCounts[identifier] = CallCount(identifier) + 1;

        if (_exceptions.TryGetValue(identifier, out var exception))
        {
            return ValueTask.FromException<TValue>(exception);
        }

        if (_handlers.TryGetValue(identifier, out var handler))
        {
            return new ValueTask<TValue>((TValue)handler(args)!);
        }

        return new ValueTask<TValue>(default(TValue)!);
    }

    public ValueTask DisposeAsync()
    {
        if (_disposeException is not null)
        {
            return ValueTask.FromException(_disposeException);
        }

        return ValueTask.CompletedTask;
    }
}
