using Kokenz.Shared.App.Chores;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Chores;

internal sealed class GetPendingChoreOccurrences
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/gateway/chores/occurrences/pending", async (
                    IChoreService choreService,
                    int? take,
                    CancellationToken cancellationToken) =>
                {
                    var result = await choreService.GetPendingOccurrences(take ?? 50, cancellationToken);

                    if (result.IsSuccess)
                    {
                        return Results.Ok(result);
                    }

                    var statusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<GetPendingChoreOccurrences>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

