using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Web.Platform.Core.Health;

/// <summary>
/// Maps the admin health endpoint for readiness checks.
/// </summary>
public sealed class HealthEndpoints : IEndpointRegistrar
{
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var configuration = endpoints.ServiceProvider.GetRequiredService<IConfiguration>();
        var options = configuration.GetSection("Health:Admin").Get<HealthAdminOptions>() ?? new HealthAdminOptions();

        var path = string.IsNullOrWhiteSpace(options.Path) ? "/admin/health" : options.Path.Trim();
        if (!path.StartsWith("/", StringComparison.Ordinal))
        {
            path = "/" + path;
        }

        // NOTE: Consider surfacing this endpoint in the staging/production admin area for visibility.
        var builder = endpoints.MapHealthChecks(path, new HealthCheckOptions
        {
            Predicate = _ => true,
            ResponseWriter = (context, report) => HealthResponseWriter.WriteAsync(context, report, options.IncludeExceptionDetails)
        });

        builder.RequireAuthorization(IdentityPolicyNames.Admin);
    }
}


