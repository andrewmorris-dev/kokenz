using Kokenz.Shared.App.Wallet;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Wallet;

internal sealed class RedeemGoal
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        private sealed record Body(Guid GoalId);

        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/wallet/redemptions", async (
                    IWalletService walletService,
                    Body body,
                    CancellationToken cancellationToken) =>
                {
                    var result = await walletService.RedeemGoal(body.GoalId, cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<RedeemGoal>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ChildProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

