using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Kokenz.Web.Platform.Core.Health;

/// <summary>
/// Writes a detailed JSON response for health check results.
/// </summary>
public static class HealthResponseWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static Task WriteAsync(HttpContext context, HealthReport report, bool includeExceptionDetails)
    {
        var payload = new
        {
            status = report.Status.ToString(),
            totalDurationMs = (long)Math.Round(report.TotalDuration.TotalMilliseconds),
            checks = report.Entries.Select(entry => new
            {
                name = entry.Key,
                status = entry.Value.Status.ToString(),
                description = entry.Value.Description,
                durationMs = (long)Math.Round(entry.Value.Duration.TotalMilliseconds),
                tags = entry.Value.Tags,
                exception = includeExceptionDetails ? entry.Value.Exception?.Message : null,
                data = entry.Value.Data
            })
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = report.Status == HealthStatus.Healthy
            ? StatusCodes.Status200OK
            : StatusCodes.Status503ServiceUnavailable;

        return context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
