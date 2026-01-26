using System.Reflection;
using Kokenz.Web.Platform.Core.Outbox;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Unit.Platform.Core.Outbox;

public sealed class OutboxWorkerHealthCheckTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task HealthyWhenHeartbeatIsFresh()
    {
        var heartbeat = new OutboxWorkerHeartbeat();
        var check = new OutboxWorkerHealthCheck(
            heartbeat,
            Options.Create(new OutboxWorkerOptions { Enabled = true }),
            Options.Create(new OutboxHealthOptions { WorkerStaleMinutes = 5 }));

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        result.Status.ShouldBe(HealthStatus.Healthy);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task DegradesWhenHeartbeatIsStale()
    {
        var heartbeat = new OutboxWorkerHeartbeat();
        SetLastBeat(heartbeat, DateTimeOffset.UtcNow.AddMinutes(-10));

        var check = new OutboxWorkerHealthCheck(
            heartbeat,
            Options.Create(new OutboxWorkerOptions { Enabled = true }),
            Options.Create(new OutboxHealthOptions { WorkerStaleMinutes = 2 }));

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        result.Status.ShouldBe(HealthStatus.Degraded);
        ((int)result.Data["ageMinutes"]).ShouldBeGreaterThan(2);
    }

    private static void SetLastBeat(OutboxWorkerHeartbeat heartbeat, DateTimeOffset value)
    {
        var field = typeof(OutboxWorkerHeartbeat).GetField(
            "_lastBeatTicks",
            BindingFlags.Instance | BindingFlags.NonPublic);
        field.ShouldNotBeNull();
        field.SetValue(heartbeat, value.UtcTicks);
    }
}
