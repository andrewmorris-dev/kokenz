using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Health check that reports whether the outbox worker heartbeat is current.
/// </summary>
public sealed class OutboxWorkerHealthCheck(
    OutboxWorkerHeartbeat heartbeat,
    IOptions<OutboxWorkerOptions> workerOptionsAccessor,
    IOptions<OutboxHealthOptions> healthOptionsAccessor) : IHealthCheck
{
    private readonly OutboxWorkerOptions _workerOptions = workerOptionsAccessor?.Value ?? new OutboxWorkerOptions();
    private readonly OutboxHealthOptions _healthOptions = healthOptionsAccessor?.Value ?? new OutboxHealthOptions();

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_workerOptions.Enabled || _healthOptions.WorkerStaleMinutes <= 0)
        {
            return Task.FromResult(HealthCheckResult.Healthy("Outbox worker heartbeat monitoring is disabled."));
        }

        var now = DateTimeOffset.UtcNow;
        var lastBeat = heartbeat.LastBeat;
        var ageMinutes = (int)Math.Max(0, Math.Round((now - lastBeat).TotalMinutes));

        var data = new Dictionary<string, object>
        {
            ["lastBeatUtc"] = lastBeat,
            ["ageMinutes"] = ageMinutes
        };

        if (heartbeat.LastFailure is { } lastFailure)
        {
            data["lastFailureUtc"] = lastFailure;
        }

        if (!string.IsNullOrWhiteSpace(heartbeat.LastError))
        {
            data["lastError"] = heartbeat.LastError!;
        }

        if (ageMinutes > _healthOptions.WorkerStaleMinutes)
        {
            return Task.FromResult(HealthCheckResult.Degraded("Outbox worker heartbeat is stale.", data: data));
        }

        return Task.FromResult(HealthCheckResult.Healthy("Outbox worker heartbeat is healthy.", data));
    }
}
