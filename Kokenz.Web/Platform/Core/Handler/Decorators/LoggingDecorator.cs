using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Handler.Decorators;

public sealed class LoggingDecoratorOptions
{
    /// <summary>Log at Warning when handler time >= this threshold (ms).</summary>
    public int SlowThresholdInMilliseconds { get; init; } = 1000;
}

public sealed class LoggingDecorator(ILogger<LoggingDecorator> logger, IHandlerContextAccessor handlerContext, IOptions<LoggingDecoratorOptions>? options = null) : IHandlerDecorator
{
    private readonly LoggingDecoratorOptions _options = options?.Value ?? new LoggingDecoratorOptions();


    public async Task<TResponse> Invoke<TRequest, TResponse>(Func<TRequest,  CancellationToken, Task<TResponse>> next,
        TRequest request, CancellationToken cancellationToken)
    {
        // Friendly operation label
        var requestType = DescribeMessageType(typeof(TRequest));
        var responseType = DescribeMessageType(typeof(TResponse));
        var operation = $"{requestType}->{responseType}";

        var currentContext = handlerContext.Current ?? new HandlerContext(null, null, null, null);

        using var scope = logger.BeginScope(new Dictionary<string, object?>
        {
            ["Operation"] = operation,
            ["RequestType"] = requestType,
            ["ResponseType"] = responseType,
            ["CorrelationId"] = currentContext.CorrelationId,
            ["IdempotencyKey"] = currentContext.IdempotencyKey,
            ["RequestId"] = currentContext.RequestId,
            ["UserId"] = currentContext.UserId
        });

        var stopwatch = Stopwatch.StartNew();
        // (Optional) OpenTelemetry tagging
        var activity = Activity.Current;
        activity?.SetTag("handler.operation", operation);
        activity?.SetTag("handler.request_type", requestType);
        activity?.SetTag("handler.response_type", responseType);
        activity?.SetTag("handler.correlation_id", currentContext.CorrelationId);
        activity?.SetTag("handler.request_id", currentContext.RequestId);

        try
        {
            if (logger.IsEnabled(LogLevel.Debug))
                logger.LogDebug("Handling {Operation}", operation);

            var result = await next(request, cancellationToken).ConfigureAwait(false);

            return result;
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            if (logger.IsEnabled(LogLevel.Warning))
                logger.LogWarning(ex, "Canceled {Operation}", operation);

            activity?.SetStatus(ActivityStatusCode.Error, "canceled");
            throw;
        }
        catch (Exception ex)
        {
            if (logger.IsEnabled(LogLevel.Error))
                logger.LogError(ex, "Error handling {Operation}", operation);

            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            var ms = stopwatch.ElapsedMilliseconds;
            activity?.SetTag("handler.duration_ms", ms);

            if (ms >= _options.SlowThresholdInMilliseconds && logger.IsEnabled(LogLevel.Warning))
                logger.LogWarning("Handled {Operation} in {ElapsedMs} ms (slow)", operation, ms);
            else if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("Handled {Operation} in {ElapsedMs} ms", operation, ms);
        }
    }

    // ---- Pretty type-name helpers with caching ----

    private static string DescribeMessageType(Type type) =>
        MessageTypeCache.GetOrAdd(type, static t =>
        {
            if (t == typeof(NoRequest))
            {
                return nameof(NoRequest);
            }

            if (t.FullName is { } fullName &&
                fullName.StartsWith("Kokenz.", StringComparison.Ordinal))
            {
                var formatted = FormatKokenzTypeName(fullName);
                if (!string.IsNullOrEmpty(formatted))
                {
                    return formatted;
                }
            }

            return PrettyTypeName(t);
        });

    private static string FormatKokenzTypeName(string fullName)
    {
        const string prefix = "Kokenz.";
        var span = fullName.AsSpan(prefix.Length);
        var buffer = new List<string>();

        foreach (var segment in span.ToString().Replace('+', '.')
                     .Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (SegmentsToSkip.Contains(segment))
                continue;

            buffer.Add(segment);
        }

        if (buffer.Count == 0)
        {
            return string.Empty;
        }

        return string.Join('.', buffer);
    }

    /// <summary>
    /// Returns a human-readable type name (e.g., <c>Dictionary&lt;string, List&lt;int&gt;&gt;</c>)
    /// instead of framework names like <c>Dictionary`2</c>.
    /// </summary>
    private static string PrettyTypeName(Type type) =>
        PrettyCache.GetOrAdd(type, static t => PrettyTypeNameUncached(t));

    private static string PrettyTypeNameUncached(Type t)
    {
        if (!t.IsGenericType) return t.Name;

        var name = t.Name;
        var tick = name.IndexOf('`');
        var baseName = tick >= 0 ? name[..tick] : name;

        var args = t.GetGenericArguments().Select(PrettyTypeNameUncached);
        return $"{baseName}<{string.Join(",", args)}>";
    }

    private static readonly ConcurrentDictionary<Type, string> MessageTypeCache = new();
    private static readonly ConcurrentDictionary<Type, string> PrettyCache = new();
    private static readonly HashSet<string> SegmentsToSkip = new(StringComparer.OrdinalIgnoreCase)
    {
        "Shared",
        "App",
        "Handler",
        "Base"
    };
}
