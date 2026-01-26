using Kokenz.Web.Client.Services;
using Kokenz.Web.Platform.Core.Endpoints;

namespace Kokenz.Web.Modules.Gateway.App.Checkout;

internal sealed class SignupCheckoutSession
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/checkout/session", async (
                    ISignupCheckoutService checkoutService,
                    CreateSignupCheckoutCommand command,
                    CancellationToken cancellationToken) =>
                {
                    var result = await checkoutService.CreateSessionAsync(command, cancellationToken);
                    var statusCode = result.StatusCode ?? StatusCodes.Status200OK;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<SignupCheckoutSession>("CreateSession")
                .WithTags("Gateway")
                .DisableAntiforgery();

            endpoints.MapGet("/api/gateway/checkout/session/{sessionId}", async (
                    ISignupCheckoutService checkoutService,
                    string sessionId,
                    CancellationToken cancellationToken) =>
                {
                    var result = await checkoutService.GetSessionAsync(sessionId, cancellationToken);
                    var statusCode = result.StatusCode ?? StatusCodes.Status200OK;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<SignupCheckoutSession>("GetSession")
                .WithTags("Gateway");
        }
    }
}
