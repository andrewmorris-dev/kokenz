using Kokenz.Web.Client.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Mvc;

namespace Kokenz.Web.Modules.Gateway.App.Pricing;

internal sealed class GetPricingPage
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/gateway/pricing", async (
                    IPricingPageService pricingPageService,
                    [FromQuery] string? channel,
                    CancellationToken cancellationToken) =>
                {
                    var result = await pricingPageService.Get(channel, cancellationToken);
                    var statusCode = result.StatusCode ?? StatusCodes.Status200OK;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<GetPricingPage>()
                .WithTags("Gateway");
        }
    }
}
