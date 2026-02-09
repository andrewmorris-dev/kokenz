using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;

namespace Kokenz.Web.Modules.Gateway.App.Profiles;

internal sealed class ConfirmParentPinReset
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/profiles/parent/pin/confirm", async (
                    IProfileSessionService sessionService,
                    Request request,
                    CancellationToken cancellationToken) =>
                {
                    var result = await sessionService.ConfirmParentPinResetAsync(
                        request.Email,
                        request.Token,
                        request.NewPin,
                        cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<ConfirmParentPinReset>()
                .WithTags("Gateway")
                .AllowAnonymous();
        }
    }

    public sealed record Request(string Email, string Token, string NewPin);
}

