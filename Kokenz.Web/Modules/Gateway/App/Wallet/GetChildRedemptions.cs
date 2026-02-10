using Kokenz.Shared.App.Wallet;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Wallet;

internal sealed class GetChildRedemptions
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/api/gateway/wallet/redemptions/children/{childProfileId:guid}", async (
                    IWalletService walletService,
                    Guid childProfileId,
                    int? take,
                    CancellationToken cancellationToken) =>
                {
                    var result = await walletService.GetChildRedemptions(childProfileId, take ?? 50, cancellationToken);

                    var statusCode = result.IsSuccess
                        ? StatusCodes.Status200OK
                        : result.StatusCode ?? StatusCodes.Status500InternalServerError;

                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<GetChildRedemptions>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

