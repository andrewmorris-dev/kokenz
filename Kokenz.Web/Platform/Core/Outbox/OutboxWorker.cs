using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Background worker that polls the outbox and dispatches integration events.
/// </summary>
public sealed class OutboxWorker(
    IOutboxProcessor processor,
    IOptions<OutboxWorkerOptions> optionsAccessor,
    ILogger<OutboxWorker> logger,
    OutboxWorkerHeartbeat heartbeat) : BackgroundService
{
    private readonly OutboxWorkerOptions _options = optionsAccessor?.Value ?? new OutboxWorkerOptions();
    private readonly OutboxWorkerHeartbeat _heartbeat = heartbeat;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Outbox worker is disabled.");
            }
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
                var processed = await processor
                    .ProcessBatchAsync(_options.BatchSize, lockDuration, stoppingToken)
                    .ConfigureAwait(false);

                if (processed == 0)
                {
                    await Task.Delay(pollDelay, stoppingToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _heartbeat.MarkFailure(ex);
                if (logger.IsEnabled(LogLevel.Error))
                {
                    logger.LogError(OutboxLogEvents.WorkerError, ex, "Outbox worker encountered an error.");
                }
                await Task.Delay(pollDelay, stoppingToken).ConfigureAwait(false);
            }
            finally
            {
                _heartbeat.Beat();
            }
        }
    }
}
