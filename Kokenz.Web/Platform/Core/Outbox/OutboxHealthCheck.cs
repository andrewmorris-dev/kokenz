using Kokenz.Web.Platform.Core.Data;
using Kokenz.Web.Platform.Core.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Platform.Core.Outbox;

/// <summary>
/// Health check that reports backlog size and age for pending outbox messages.
/// </summary>
public sealed class OutboxHealthCheck(IKokenzDb db, IOptions<OutboxHealthOptions> optionsAccessor) : IHealthCheck
{
    private readonly OutboxHealthOptions _options = optionsAccessor?.Value ?? new OutboxHealthOptions();

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return HealthCheckResult.Healthy("Outbox health monitoring is disabled.");
        }

        var now = DateTimeOffset.UtcNow;
        var query = db.OutboxMessages.AsNoTracking()
            .Where(message =>
                message.Status == OutboxStatus.Processing ||
                (message.Status == OutboxStatus.Pending && message.NextAttemptOn <= now));

        var backlog = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var data = new Dictionary<string, object>
        {
            ["backlog"] = backlog
        };

        var ageMinutes = 0;
        if (backlog > 0)
        {
            var oldestCreatedOn = await query.MinAsync(message => message.CreatedOn, cancellationToken).ConfigureAwait(false);
            var age = now - oldestCreatedOn;
            ageMinutes = (int)Math.Max(0, Math.Round(age.TotalMinutes));
        }
        data["oldestMinutes"] = ageMinutes;

        var degraded = false;
        if ((_options.MaxBacklog > 0 && backlog > _options.MaxBacklog) ||
            (_options.MaxOldestMinutes > 0 && ageMinutes > _options.MaxOldestMinutes))
        {
            degraded = true;
        }

        if (_options.MaxDeadCount > 0 || _options.MaxDeadMinutes > 0)
        {
            var deadQuery = db.OutboxMessages.AsNoTracking()
                .Where(message => message.Status == OutboxStatus.Dead);
            var deadCount = await deadQuery.CountAsync(cancellationToken).ConfigureAwait(false);
            data["deadCount"] = deadCount;

            var deadOldestMinutes = 0;
            if (deadCount > 0)
            {
                var deadOldestOn = await deadQuery.MinAsync(message => message.LastModifiedOn, cancellationToken)
                    .ConfigureAwait(false);
                deadOldestMinutes = (int)Math.Max(0, Math.Round((now - deadOldestOn).TotalMinutes));
            }
            data["deadOldestMinutes"] = deadOldestMinutes;

            if ((_options.MaxDeadCount > 0 && deadCount > _options.MaxDeadCount) ||
                (_options.MaxDeadMinutes > 0 && deadOldestMinutes > _options.MaxDeadMinutes))
            {
                degraded = true;
            }
        }

        if (degraded)
        {
            return HealthCheckResult.Degraded("Outbox health thresholds exceeded.", data: data);
        }

        return HealthCheckResult.Healthy("Outbox health is within thresholds.", data);
    }
}
