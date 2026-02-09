using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;

namespace Kokenz.Web.Modules.Gateway.App.Profiles;

internal sealed class SelectProfileApp
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/profiles/select-app", async (
                    IProfileSessionService sessionService,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var result = await sessionService.SelectProfileAsync(
                        request.ProfileId,
                        request.Pin,
                        cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<SelectProfileApp>()
                .WithTags("Gateway")
                .RequireAuthorization();
        }
    }

    public sealed record Request(Guid ProfileId, string? Pin);
}

