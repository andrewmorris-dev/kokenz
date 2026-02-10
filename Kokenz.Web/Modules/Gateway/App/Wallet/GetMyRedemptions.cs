using Kokenz.Shared.App.Wallet;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Wallet;

internal sealed class GetMyRedemptions
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/gateway/wallet/redemptions/me", async (
                    IWalletService walletService,
                    int? take,
                    CancellationToken cancellationToken) =>
                {
                    var result = await walletService.GetMyRedemptions(take ?? 50, cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<GetMyRedemptions>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ChildProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

