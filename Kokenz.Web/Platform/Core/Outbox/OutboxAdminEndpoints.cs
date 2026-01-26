using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Web.Platform.Core.Outbox;

public sealed class OutboxAdminEndpoints : IEndpointRegistrar
{
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var configuration = endpoints.ServiceProvider.GetRequiredService<IConfiguration>();
        var options = configuration.GetSection("Outbox:Admin").Get<OutboxAdminOptions>() ?? new OutboxAdminOptions();
        if (!options.Enabled)
        {
            return;
        }

        var group = endpoints.MapGroup("/api/platform/outbox");
        if (!string.IsNullOrWhiteSpace(options.Policy))
        {
            group.RequireAuthorization(options.Policy);
        }

        group.MapGet("/dead", async (
                int? skip,
                int? take,
                IOutboxAdmin admin,
                CancellationToken cancellationToken) =>
            {
                var resolvedSkip = Math.Max(0, skip ?? 0);
                var requestedTake = take ?? options.MaxPageSize;
                var resolvedTake = Math.Clamp(requestedTake, 1, Math.Max(1, options.MaxPageSize));

                var messages = await admin.ListDeadAsync(resolvedSkip, resolvedTake, cancellationToken);
                return Results.Ok(messages);
            })
            .WithName(nameof(OutboxAdminEndpoints) + ".Dead");

        group.MapPost("/dead/requeue", async (
                RequeueRequest request,
                IOutboxAdmin admin,
                CancellationToken cancellationToken) =>
            {
                if (request.MessageIds is null || request.MessageIds.Length == 0)
                {
                    return Results.BadRequest(new { error = "MessageIds are required." });
                }

                var requeued = await admin.RequeueDeadAsync(request.MessageIds, cancellationToken);
                return Results.Ok(new { requeued });
            })
            .WithName(nameof(OutboxAdminEndpoints) + ".Requeue");
    }

    public sealed record RequeueRequest(long[] MessageIds);
}
