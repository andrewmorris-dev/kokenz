using Kokenz.Web.Client.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Mvc;

namespace Kokenz.Web.Modules.Gateway.App.Home;

internal sealed class GetHomePage
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/gateway/home", async (
                    IHomePageService homePageService,
                    [FromQuery] string? channel,
                    CancellationToken cancellationToken) =>
                {
                    var result = await homePageService.Get(channel, cancellationToken);
                    var statusCode = result.StatusCode ?? StatusCodes.Status200OK;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<GetHomePage>()
                .WithTags("Gateway");
        }
    }
}
