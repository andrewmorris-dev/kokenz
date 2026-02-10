using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Wallet.App.Problems;

/// <summary>
/// Maps Wallet module exceptions to HTTP problem descriptors for module API responses.
/// </summary>
/// <remarks>
/// Used by the module API exception middleware to produce RFC7807 <c>ProblemDetails</c> and by the Gateway to translate
/// in-process exceptions into result problems.
/// </remarks>
internal sealed class WalletExceptionProblemMapper : IExceptionProblemMapper
{
    public bool TryMap(Exception exception, out ProblemDescriptor problem)
    {
        switch (exception)
        {
            case WalletAccountNotFoundException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status404NotFound,
                    "Wallet account not found.",
                    Detail: "Token account is not available.",
                    Code: "wallet_account_not_found",
                    Extensions: BuildExtensions(ex.HouseholdId, ex.ChildProfileId));
                return true;

            case InsufficientTokenBalanceException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Insufficient token balance.",
                    Detail: "Insufficient token balance.",
                    Code: "insufficient_tokens",
                    Extensions: new Dictionary<string, object?>
                    {
                        ["householdId"] = ex.HouseholdId.ToString("D"),
                        ["childProfileId"] = ex.ChildProfileId.ToString("D"),
                        ["currentBalance"] = ex.CurrentBalance,
                        ["requestedDelta"] = ex.RequestedDelta
                    });
                return true;

            default:
                problem = default!;
                return false;
        }
    }

    private static IReadOnlyDictionary<string, object?> BuildExtensions(Guid householdId, Guid childProfileId)
        => new Dictionary<string, object?>
        {
            ["householdId"] = householdId.ToString("D"),
            ["childProfileId"] = childProfileId.ToString("D")
        };
}

