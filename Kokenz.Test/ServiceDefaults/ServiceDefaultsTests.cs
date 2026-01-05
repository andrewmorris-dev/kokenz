using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Trace;
using Xunit;

namespace Kokenz.Test.ServiceDefaults;

public class ServiceDefaultsTests
{
    private static readonly string[] LiveTags = { "live" };

    [Fact]
    public void AddServiceDefaultsRegistersHealthChecks()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] = "http://localhost:4317";

        builder.AddServiceDefaults();

        using var provider = builder.Services.BuildServiceProvider();
        provider.GetRequiredService<TracerProvider>();
        provider.GetService<HealthCheckService>().ShouldNotBeNull();

        var filter = GetPrivateMethod("ShouldTraceRequest");
        var context = new DefaultHttpContext();
        context.Request.Path = "/health";
        var shouldTrace = (bool)filter.Invoke(null, new object[] { context })!;

        shouldTrace.ShouldBeFalse();
    }

    [Fact]
    public void MapDefaultEndpointsInDevelopmentDoesNotThrow()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.AddServiceDefaults();

        var app = builder.Build();

        app.MapDefaultEndpoints();

        app.Environment.IsDevelopment().ShouldBeTrue();

        var predicate = GetPrivateMethod("IsLiveCheck");
        var registration = new HealthCheckRegistration(
            "live",
            _ => new TestHealthCheck(),
            HealthStatus.Healthy,
            LiveTags);
        var isLive = (bool)predicate.Invoke(null, new object[] { registration })!;

        isLive.ShouldBeTrue();
    }

    private static MethodInfo GetPrivateMethod(string name)
    {
        return typeof(Extensions).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)!;
    }

    private sealed class TestHealthCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(HealthCheckResult.Healthy());
        }
    }
}
