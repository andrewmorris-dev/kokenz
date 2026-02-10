using Kokenz.Shared.App.Wallet;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Wallet;

internal sealed class GrantGoalRedemption
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        private sealed record Body(Guid GoalId, int? TokensToCharge, string? OverrideReason);

        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/wallet/redemptions/children/{childProfileId:guid}/grant", async (
                    IWalletService walletService,
                    Guid childProfileId,
                    Body body,
                    CancellationToken cancellationToken) =>
                {
                    var result = await walletService.GrantGoalRedemption(
                        childProfileId,
                        body.GoalId,
                        body.TokensToCharge,
                        body.OverrideReason,
                        cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<GrantGoalRedemption>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

