using System.Text.Json;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Background worker that polls the outbox and dispatches integration events.
/// </summary>
public sealed class OutboxWorker(
    IServiceProvider serviceProvider,
    IOptions<OutboxWorkerOptions> optionsAccessor,
    ILogger<OutboxWorker> logger) : BackgroundService
{
    private readonly OutboxWorkerOptions _options = optionsAccessor?.Value ?? new OutboxWorkerOptions();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Outbox worker is disabled.");
            return;
        }

        var workers = Enumerable.Range(0, Math.Max(1, _options.WorkerCount))
            .Select(_ => Task.Run(() => RunWorkerAsync(stoppingToken), stoppingToken))
            .ToArray();

        await Task.WhenAll(workers).ConfigureAwait(false);
    }

    private async Task RunWorkerAsync(CancellationToken stoppingToken)
    {
        var pollDelay = TimeSpan.FromSeconds(Math.Max(1, _options.PollSeconds));
        var lockDuration = TimeSpan.FromSeconds(Math.Max(5, _options.LockSeconds));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var batch = await ClaimBatchAsync(lockDuration, stoppingToken).ConfigureAwait(false);

                if (await WaitForWorkAsync(batch, pollDelay, stoppingToken).ConfigureAwait(false))
                {
                    continue;
                }

                foreach (var message in batch)
                {
                    await ProcessMessageAsync(message, stoppingToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox worker encountered an error.");
                await Task.Delay(pollDelay, stoppingToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<IReadOnlyList<Data.Entities.OutboxMessage>> ClaimBatchAsync(
        TimeSpan lockDuration,
        CancellationToken stoppingToken)
    {
        using var scope = serviceProvider.CreateScope();
        var queue = scope.ServiceProvider.GetRequiredService<IOutboxQueue>();
        return await queue.ClaimBatchAsync(_options.BatchSize, lockDuration, stoppingToken).ConfigureAwait(false);
    }

    private static async Task<bool> WaitForWorkAsync(
        IReadOnlyList<Data.Entities.OutboxMessage> batch,
        TimeSpan pollDelay,
        CancellationToken stoppingToken)
    {
        if (batch.Count > 0)
        {
            return false;
        }

        await Task.Delay(pollDelay, stoppingToken).ConfigureAwait(false);
        return true;
    }

    private async Task ProcessMessageAsync(Data.Entities.OutboxMessage message, CancellationToken stoppingToken)
    {
        using var messageScope = serviceProvider.CreateScope();
        var queue = messageScope.ServiceProvider.GetRequiredService<IOutboxQueue>();
        var dispatcher = messageScope.ServiceProvider.GetRequiredService<IEventDispatcher>();
        var registry = messageScope.ServiceProvider.GetRequiredService<IEventRegistry>();
        var contextAccessor = messageScope.ServiceProvider.GetService<IHandlerContextAccessor>();

        try
        {
            var @event = DeserializeEvent(message, registry);
            using var contextScope = contextAccessor?.Set(BuildContext(message));
            await dispatcher.Dispatch(new[] { @event }, stoppingToken).ConfigureAwait(false);
            await queue.MarkProcessedAsync(message, stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            await HandleFailureAsync(queue, message, ex, stoppingToken).ConfigureAwait(false);
        }
    }

    private static IEvent DeserializeEvent(Data.Entities.OutboxMessage message, IEventRegistry registry)
    {
        if (!registry.TryResolve(message.MessageType, out var eventType))
        {
            throw new InvalidOperationException($"Outbox event type '{message.MessageType}' is not registered.");
        }

        var deserialized = JsonSerializer.Deserialize(message.PayloadJson, eventType, JsonOptions);
        if (deserialized is not IEvent @event)
        {
            throw new InvalidOperationException($"Outbox message {message.Id} payload could not be deserialized to {message.MessageType}.");
        }

        return @event;
    }

    private async Task HandleFailureAsync(
        IOutboxQueue queue,
        Data.Entities.OutboxMessage message,
        Exception exception,
        CancellationToken stoppingToken)
    {
        if (message.AttemptCount >= _options.MaxAttempts)
        {
            await queue.MarkDeadAsync(message, exception, stoppingToken).ConfigureAwait(false);
            if (logger.IsEnabled(LogLevel.Error))
            {
                logger.LogError(
                    exception,
                    "Outbox message {MessageId} moved to dead-letter after {Attempts} attempts.",
                    message.Id,
                    message.AttemptCount);
            }
            return;
        }

        var nextAttempt = ComputeNextAttemptOn(message.AttemptCount);
        await queue.MarkFailedAsync(message, exception, nextAttempt, stoppingToken).ConfigureAwait(false);
        if (logger.IsEnabled(LogLevel.Warning))
        {
            logger.LogWarning(
                exception,
                "Outbox message {MessageId} failed; retry scheduled at {NextAttemptOn}.",
                message.Id,
                nextAttempt);
        }
    }

    private static HandlerContext BuildContext(Data.Entities.OutboxMessage message)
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

    private static DateTimeOffset ComputeNextAttemptOn(int attempts)
    {
        var delaySeconds = Math.Min(60, Math.Pow(2, Math.Max(1, attempts)));
        return DateTimeOffset.UtcNow.AddSeconds(delaySeconds);
    }
}
