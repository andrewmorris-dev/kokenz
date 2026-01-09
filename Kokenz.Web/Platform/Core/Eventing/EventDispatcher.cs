using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Kokenz.Web.Platform.Base;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Eventing;

/// <summary>
/// Default event dispatcher that invokes all registered handlers for each event.
/// </summary>
public sealed class EventDispatcher(
    IServiceProvider serviceProvider,
    ILogger<EventDispatcher> logger,
    IOptions<EventDispatcherOptions>? optionsAccessor = null) : IEventDispatcher
{
    private readonly EventDispatcherOptions _options = optionsAccessor?.Value ?? new EventDispatcherOptions();

    public async Task Dispatch(IEnumerable<IEvent> events, CancellationToken cancellationToken = default)
    {
        if (events is null)
        {
            return;
        }

        foreach (var @event in events)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await DispatchEventAsync(@event, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task DispatchEventAsync(IEvent @event, CancellationToken cancellationToken)
    {
        var (handlers, method) = ResolveHandlers(@event);
        if (handlers.Length == 0)
        {
            return;
        }

        if (!_options.ContinueOnHandlerErrorForOutboxEvents || @event is not IOutboxEvent)
        {
            await DispatchFailFastAsync(@event, handlers, method, cancellationToken).ConfigureAwait(false);
            return;
        }

        var failures = await DispatchContinueOnErrorAsync(@event, handlers, method, cancellationToken).ConfigureAwait(false);
        if (failures.Count == 0)
        {
            return;
        }

        if (failures.Count == 1)
        {
            ThrowPreservingStack(failures[0]);
        }

        throw new AggregateException(failures);
    }

    private async Task DispatchFailFastAsync(
        IEvent @event,
        object[] handlers,
        MethodInfo method,
        CancellationToken cancellationToken)
    {
        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await InvokeHandlerAsync(handler, method, @event, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                var root = UnwrapException(ex);
                if (logger.IsEnabled(LogLevel.Error))
                {
                    logger.LogError(ex, "Error handling event {EventType}", @event.GetType().Name);
                }
                ThrowPreservingStack(root);
            }
        }
    }

    private async Task<List<Exception>> DispatchContinueOnErrorAsync(
        IEvent @event,
        object[] handlers,
        MethodInfo method,
        CancellationToken cancellationToken)
    {
        var failures = new List<Exception>();

        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await InvokeHandlerAsync(handler, method, @event, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                var root = UnwrapException(ex);
                if (logger.IsEnabled(LogLevel.Error))
                {
                    logger.LogError(ex, "Error handling event {EventType}", @event.GetType().Name);
                }
                failures.Add(root);
            }
        }

        return failures;
    }

    private (object[] Handlers, MethodInfo Method) ResolveHandlers(IEvent @event)
    {
        var handlerType = typeof(IEventHandler<>).MakeGenericType(@event.GetType());
        var handlers = serviceProvider.GetServices(handlerType)?.Cast<object>().ToArray() ?? Array.Empty<object>();
        var method = handlerType.GetMethod(nameof(IEventHandler<IEvent>.Handle))!;
        return (handlers, method);
    }

    private static async Task InvokeHandlerAsync(
        object handler,
        MethodInfo method,
        IEvent @event,
        CancellationToken cancellationToken)
    {
        var task = (Task)method.Invoke(handler, new object[] { @event, cancellationToken })!;
        await task.ConfigureAwait(false);
    }

    private static Exception UnwrapException(Exception ex) =>
        ex is TargetInvocationException tie && tie.InnerException is not null ? tie.InnerException : ex;

    [DoesNotReturn]
    private static void ThrowPreservingStack(Exception exception)
    {
        ExceptionDispatchInfo.Capture(exception).Throw();
        throw exception;
    }
}
