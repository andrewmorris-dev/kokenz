using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Wallet.Ledger;

/// <summary>
/// Shared in-process contract for reconciling a child's cached wallet balance from the append-only ledger.
/// </summary>
/// <remarks>
/// Intended for Gateway orchestration and development/admin tooling. This is not a normal token-affecting business action.
/// </remarks>
public class ReconcileChildBalance
{
    public static readonly string[] RequiredPolicies =
    [
        IdentityPolicyNames.ParentProfile,
        IdentityPolicyNames.ActiveAccount,
        IdentityPolicyNames.Admin
    ];

    public sealed record Request(
        Guid ChildProfileId,
        bool VerifyLedger = true) : IAuthorizeRequest
    {
        IReadOnlyCollection<string> IAuthorizeRequest.Policies => RequiredPolicies;
    }

    public sealed record Response(
        Guid ChildProfileId,
        int CachedBalanceBefore,
        int LedgerBalance,
        int CachedBalanceAfter,
        bool WasRepaired,
        Guid? LatestLedgerEntryId,
        int LedgerEntryCount,
        bool VerifiedLedger);
}
