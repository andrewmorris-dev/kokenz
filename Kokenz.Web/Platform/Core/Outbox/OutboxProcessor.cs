using System.Text.Json;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Processes pending outbox messages and dispatches integration handlers.
/// </summary>
public sealed class OutboxProcessor(
    IServiceProvider serviceProvider,
    IOptions<OutboxWorkerOptions> optionsAccessor,
    ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    private readonly OutboxWorkerOptions _options = optionsAccessor?.Value ?? new OutboxWorkerOptions();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public Task<int> ProcessBatchAsync(int batchSize, TimeSpan lockDuration, CancellationToken cancellationToken) =>
        ProcessBatchAsync(batchSize, lockDuration, messageTypes: null, cancellationToken);

    public async Task<int> ProcessBatchAsync(
        int batchSize,
        TimeSpan lockDuration,
        IReadOnlyCollection<string>? messageTypes,
        CancellationToken cancellationToken)
    {
        var batch = await ClaimBatchAsync(batchSize, lockDuration, messageTypes, cancellationToken).ConfigureAwait(false);
        foreach (var message in batch)
        {
            await ProcessMessageAsync(message, lockDuration, cancellationToken).ConfigureAwait(false);
        }

        return batch.Count;
    }

    private async Task<IReadOnlyList<OutboxMessage>> ClaimBatchAsync(
        int batchSize,
        TimeSpan lockDuration,
        IReadOnlyCollection<string>? messageTypes,
        CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();
        return await queue.ClaimBatchAsync(batchSize, lockDuration, messageTypes, cancellationToken).ConfigureAwait(false);
    }

    private async Task ProcessMessageAsync(OutboxMessage message, TimeSpan lockDuration, CancellationToken cancellationToken)
    {
        using var messageScope = serviceProvider.CreateScope();
        var queue = messageScope.ServiceProvider.GetRequiredService<IOutboxQueue>();
        var dispatcher = messageScope.ServiceProvider.GetRequiredService<IEventDispatcher>();
        var registry = messageScope.ServiceProvider.GetRequiredService<IEventRegistry>();
        var contextAccessor = messageScope.ServiceProvider.GetService<IHandlerContextAccessor>();
        using var renewalCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var renewalTask = RenewLockAsync(queue, message, lockDuration, renewalCts.Token);

        try
        {
            var @event = DeserializeEvent(message, registry);
            using var contextScope = contextAccessor?.Set(BuildContext(message));
            await dispatcher.Dispatch(new[] { @event }, cancellationToken).ConfigureAwait(false);
            await renewalCts.CancelAsync().ConfigureAwait(false);
            await renewalTask.ConfigureAwait(false);
            await queue.MarkProcessedAsync(message, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await renewalCts.CancelAsync().ConfigureAwait(false);
            await renewalTask.ConfigureAwait(false);
            throw;
        }
        catch (Exception ex)
        {
            await renewalCts.CancelAsync().ConfigureAwait(false);
            await renewalTask.ConfigureAwait(false);
            await HandleFailureAsync(queue, message, ex, cancellationToken).ConfigureAwait(false);
        }
    }

    private static IEvent DeserializeEvent(OutboxMessage message, IEventRegistry registry)
    {
        if (!registry.TryResolve(message.MessageType, out var eventType))
        {
            throw new OutboxNonRetryableException($"Outbox event type '{message.MessageType}' is not registered.");
        }

        var deserialized = JsonSerializer.Deserialize(message.PayloadJson, eventType, JsonOptions);
        if (deserialized is not IEvent @event)
        {
            throw new OutboxNonRetryableException(
                $"Outbox message {message.Id} payload could not be deserialized to {message.MessageType}.");
        }

        return @event;
    }

    private async Task HandleFailureAsync(
        IOutboxQueue queue,
        OutboxMessage message,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (IsNonRetryable(exception))
        {
            await queue.MarkDeadAsync(message, exception, cancellationToken).ConfigureAwait(false);
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(
                    OutboxLogEvents.MessageDeadLettered,
                    exception,
                    "Outbox message {MessageId} moved to dead-letter due to non-retryable failure.",
                    message.Id);
            }
            return;
        }

        if (message.AttemptCount >= _options.MaxAttempts)
        {
            await queue.MarkDeadAsync(message, exception, cancellationToken).ConfigureAwait(false);
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(
                    OutboxLogEvents.MessageDeadLettered,
                    exception,
                    "Outbox message {MessageId} moved to dead-letter after {Attempts} attempts.",
                    message.Id,
                    message.AttemptCount);
            }
            return;
        }

        var nextAttempt = ComputeNextAttemptOn(message.AttemptCount);
        await queue.MarkFailedAsync(message, exception, nextAttempt, cancellationToken).ConfigureAwait(false);
        if (logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning(
                OutboxLogEvents.MessageFailed,
                exception,
                "Outbox message {MessageId} failed; retry scheduled at {NextAttemptOn}.",
                message.Id,
                nextAttempt);
        }
    }

    private static HandlerContext BuildContext(OutboxMessage message)
    {
        var correlationId = string.IsNullOrWhiteSpace(message.CorrelationId)
            ? Guid.NewGuid().ToString("N")
            : message.CorrelationId;

        return new HandlerContext(
            UserId: null,
            RequestId: Guid.NewGuid().ToString("N"),
            CorrelationId: correlationId,
            IdempotencyKey: message.DedupKey);
    }

    private DateTimeOffset ComputeNextAttemptOn(int attempts)
    {
        var baseDelay = Math.Max(1, _options.RetryBaseSeconds);
        var maxDelay = Math.Max(baseDelay, _options.RetryMaxSeconds);
        var exponent = Math.Pow(2, Math.Max(0, attempts - 1));
        var delaySeconds = Math.Min(maxDelay, baseDelay * exponent);
        if (_options.RetryJitterSeconds > 0)
        {
            delaySeconds += Random.Shared.Next(0, _options.RetryJitterSeconds + 1);
        }
        return DateTimeOffset.UtcNow.AddSeconds(delaySeconds);
    }

    private static bool IsNonRetryable(Exception exception)
    {
        if (exception is OutboxNonRetryableException)
        {
            return true;
        }

        if (exception is AggregateException aggregate)
        {
            return aggregate.Flatten().InnerExceptions.Any(IsNonRetryable);
        }

        return exception.InnerException is not null && IsNonRetryable(exception.InnerException);
    }

    private static async Task RenewLockAsync(
        IOutboxQueue queue,
        OutboxMessage message,
        TimeSpan lockDuration,
        CancellationToken cancellationToken)
    {
        if (lockDuration <= TimeSpan.Zero)
        {
            return;
        }

        var renewalDelay = TimeSpan.FromSeconds(Math.Max(1, lockDuration.TotalSeconds * 0.5));

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(renewalDelay, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var unlockedOn = DateTimeOffset.UtcNow.Add(lockDuration);
            var extended = await queue.ExtendLockAsync(message, unlockedOn, cancellationToken).ConfigureAwait(false);
            if (!extended)
            {
                break;
            }
        }
    }
}
