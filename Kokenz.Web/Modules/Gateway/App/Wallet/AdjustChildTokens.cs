using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Gateway.App.Wallet;

internal sealed class AdjustChildTokens
{
    private sealed record Body(int Amount, string Reason, string? ReferenceType, Guid? ReferenceId);

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/gateway/wallet/children/{childProfileId:guid}/adjustments", async (
                    IWalletService walletService,
                    Guid childProfileId,
                    Body body,
                    CancellationToken cancellationToken) =>
                {
                    var result = await walletService.AdjustChildTokens(
                        childProfileId,
                        body.Amount,
                        body.Reason,
                        body.ReferenceType,
                        body.ReferenceId,
                        cancellationToken);

                    if (result.IsSuccess)
                    {
                        return Results.Ok(result);
                    }

                    var statusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<AdjustChildTokens>()
                .WithTags("Gateway")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile, IdentityPolicyNames.ActiveAccount);
        }
    }
}

