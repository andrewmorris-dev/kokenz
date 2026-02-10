using Kokenz.Shared.App.Chores;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Chores;

internal sealed class CompleteChoreOccurrence
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/chores/occurrences/{occurrenceId:guid}/complete", async (
                    IChoreService choreService,
                    Guid occurrenceId,
                    CancellationToken cancellationToken) =>
                {
                    var result = await choreService.CompleteOccurrence(occurrenceId, cancellationToken);

                    if (result.IsSuccess)
                    {
                        return Results.Ok(result);
                    }

                    var statusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<CompleteChoreOccurrence>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ChildProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

