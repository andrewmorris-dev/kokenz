using Kokenz.Shared.App.Goals;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Modules.Gateway.App.Goals;

/// <summary>
/// Gateway (BFF) HTTP endpoint for listing goals for the active household context.
/// </summary>
internal sealed class GetGoals
{
    /// <summary>
    /// Registers the Gateway endpoint <c>GET /api/gateway/goals</c>.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps the gateway route used by first-party clients to list goals.
        /// </summary>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/gateway/goals", async (
                    IGoalService goalService,
                    CancellationToken cancellationToken) =>
                {
                    var result = await goalService.Get(cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<GetGoals>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}
