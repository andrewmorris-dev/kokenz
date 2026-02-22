using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Web.Modules.Gateway.App.Wallet;

internal sealed class ReconcileChildBalance
{
    private sealed class MaintenanceOptions
    {
        public bool ReconcileBalanceEnabled { get; init; }
    }

    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            var configuration = endpoints.ServiceProvider.GetRequiredService<IConfiguration>();
            var options = configuration.GetSection("Wallet:Maintenance").Get<MaintenanceOptions>() ?? new MaintenanceOptions();

            if (!options.ReconcileBalanceEnabled)
            {
                return;
            }

            var route = endpoints.MapPost("/api/gateway/wallet/children/{childProfileId:guid}/reconcile-balance", async (
                    IWalletService walletService,
                    Guid childProfileId,
                    bool? verifyLedger,
                    CancellationToken cancellationToken) =>
                {
                    var result = await walletService.ReconcileChildBalance(
                        childProfileId,
                        verifyLedger ?? true,
                        cancellationToken);

                    if (result.IsSuccess)
                    {
                        return Results.Ok(result);
                    }

                    var statusCode = result.StatusCode ?? StatusCodes.Status500InternalServerError;
                    return Results.Json(result, statusCode: statusCode);
                })
                .WithModuleName<ReconcileChildBalance>()
                .WithTags("Gateway")
                .RequireAuthorization(Kokenz.Web.Shared.Wallet.Ledger.ReconcileChildBalance.RequiredPolicies);
        }
    }
}
