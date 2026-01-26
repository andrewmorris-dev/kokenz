using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Background worker that prunes processed and dead outbox messages.
/// </summary>
public sealed class OutboxRetentionWorker(
    IServiceProvider serviceProvider,
    IOptions<OutboxRetentionOptions> optionsAccessor,
    ILogger<OutboxRetentionWorker> logger) : BackgroundService
{
    private readonly OutboxRetentionOptions _options = optionsAccessor?.Value ?? new OutboxRetentionOptions();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Outbox retention worker is disabled.");
            }
            return;
        }

        var pollDelay = TimeSpan.FromMinutes(Math.Max(1, _options.PollMinutes));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<OutboxRetentionProcessor>();
                var result = await processor.ExecuteAsync(stoppingToken).ConfigureAwait(false);

                if (result.TotalDeleted > 0 && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "Outbox retention removed {ProcessedDeleted} processed and {DeadDeleted} dead messages.",
                        result.ProcessedDeleted,
                        result.DeadDeleted);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                if (logger.IsEnabled(LogLevel.Error))
                {
                    logger.LogError(OutboxLogEvents.RetentionError, ex, "Outbox retention worker encountered an error.");
                }
            }

            await Task.Delay(pollDelay, stoppingToken).ConfigureAwait(false);
        }
    }
}
