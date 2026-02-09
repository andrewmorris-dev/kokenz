using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;

namespace Kokenz.Web.Modules.Gateway.App.Profiles;

internal sealed class LockProfile
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/profiles/lock", async (
                    IProfileSessionService sessionService,
                    CancellationToken cancellationToken) =>
                {
                    var result = await sessionService.LockAsync(cancellationToken);
                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<LockProfile>()
                .WithTags("Gateway")
                .RequireAuthorization();
        }
    }
}

