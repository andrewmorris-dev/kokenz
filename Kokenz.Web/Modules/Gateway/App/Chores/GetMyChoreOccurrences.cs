using Kokenz.Shared.App.Chores;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Chores;

internal sealed class GetMyChoreOccurrences
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/gateway/chores/occurrences/me", async (
                    IChoreService choreService,
                    int? take,
                    CancellationToken cancellationToken) =>
                {
                    var result = await choreService.GetMyOccurrences(take ?? 50, cancellationToken);

                    if (result.IsSuccess)
                    {
                        return Results.Ok(result);
                    }

                    var statusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<GetMyChoreOccurrences>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ChildProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

