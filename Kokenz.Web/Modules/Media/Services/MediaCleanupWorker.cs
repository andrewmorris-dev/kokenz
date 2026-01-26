using Kokenz.Web.Modules.Media.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Media.Services;

public sealed class MediaCleanupWorker(
    IServiceProvider serviceProvider,
    IOptions<MediaCleanupOptions> optionsAccessor,
    ILogger<MediaCleanupWorker> logger) : BackgroundService
{
    private readonly MediaCleanupOptions _options = optionsAccessor?.Value ?? new MediaCleanupOptions();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Media cleanup worker is disabled.");
            }
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var nextRun = GetNextRun(DateTimeOffset.Now, _options.RunAtHourLocal, _options.RunAtMinuteLocal);
            var delay = nextRun - DateTimeOffset.Now;
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, stoppingToken).ConfigureAwait(false);
            }

            try
            {
                using var scope = serviceProvider.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<MediaCleanupProcessor>();
                var result = await processor.ExecuteAsync(stoppingToken).ConfigureAwait(false);

                if (result.TotalProcessed > 0 && logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "Media cleanup removed {DeletedCount} assets ({SkippedCount} skipped).",
                        result.DeletedCount,
                        result.SkippedCount);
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
                    logger.LogError(ex, "Media cleanup worker encountered an error.");
                }
            }
        }
    }

    private static DateTimeOffset GetNextRun(DateTimeOffset now, int hour, int minute)
    {
        var scheduled = new DateTimeOffset(now.Year, now.Month, now.Day, hour, minute, 0, now.Offset);
        return scheduled <= now ? scheduled.AddDays(1) : scheduled;
    }
}
