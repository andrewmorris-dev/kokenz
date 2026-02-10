using Kokenz.Shared.App.Chores;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Chores;

internal sealed class RejectChoreOccurrence
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        private sealed record Body(string? Reason);

        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/chores/occurrences/{occurrenceId:guid}/reject", async (
                    IChoreService choreService,
                    Guid occurrenceId,
                    Body body,
                    CancellationToken cancellationToken) =>
                {
                    var result = await choreService.RejectOccurrence(occurrenceId, body.Reason, cancellationToken);

                    if (result.IsSuccess)
                    {
                        return Results.Ok(result);
                    }

                    var statusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<RejectChoreOccurrence>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

