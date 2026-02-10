using Kokenz.Shared.App.Wallet;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Wallet;

internal sealed class RejectRedemption
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        private sealed record Body(string? Reason);

        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/wallet/redemptions/{redemptionId:guid}/reject", async (
                    IWalletService walletService,
                    Guid redemptionId,
                    Body body,
                    CancellationToken cancellationToken) =>
                {
                    var result = await walletService.RejectRedemption(redemptionId, body.Reason, cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<RejectRedemption>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

