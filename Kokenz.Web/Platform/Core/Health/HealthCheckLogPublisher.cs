using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Platform.Core.Health;

/// <summary>
/// Logs non-healthy health check results for alerting.
/// </summary>
public sealed class HealthCheckLogPublisher(ILogger<HealthCheckLogPublisher> logger) : IHealthCheckPublisher
{
    public Task PublishAsync(HealthReport report, CancellationToken cancellationToken)
    {
        foreach (var (name, entry) in report.Entries)
        {
            if (entry.Status == HealthStatus.Healthy)
            {
                continue;
            }

            var level = entry.Status == HealthStatus.Unhealthy ? LogLevel.Error : LogLevel.Warning;
            if (!logger.IsEnabled(level))
            {
                continue;
            }

            logger.Log(
                level,
                entry.Exception,
                "HealthCheck failed {CheckName} {Status} {Description} {@Data}",
                name,
                entry.Status,
                entry.Description,
                entry.Data);
        }

        return Task.CompletedTask;
    }
}
