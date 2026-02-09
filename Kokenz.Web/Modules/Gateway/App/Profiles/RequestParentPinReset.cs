using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;

namespace Kokenz.Web.Modules.Gateway.App.Profiles;

internal sealed class RequestParentPinReset
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/profiles/parent/pin/reset", async (
                    IProfileSessionService sessionService,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var result = await sessionService.RequestParentPinResetAsync(request.Email, cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status202Accepted
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<RequestParentPinReset>()
                .WithTags("Gateway")
                .AllowAnonymous();
        }
    }

    public sealed record Request(string Email);
}

