using Kokenz.Shared.App.Wallet;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Wallet;

internal sealed class ApproveRedemption
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        private sealed record Body(int? TokensToCharge, string? OverrideReason);

        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/wallet/redemptions/{redemptionId:guid}/approve", async (
                    IWalletService walletService,
                    Guid redemptionId,
                    Body body,
                    CancellationToken cancellationToken) =>
                {
                    var result = await walletService.ApproveRedemption(
                        redemptionId,
                        body.TokensToCharge,
                        body.OverrideReason,
                        cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<ApproveRedemption>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

