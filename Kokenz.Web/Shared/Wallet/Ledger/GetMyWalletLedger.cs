using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Wallet.Ledger;

/// <summary>
/// Defines the shared request/response contract for loading the active child's wallet ledger.
/// </summary>
public class GetMyWalletLedger
{
    public sealed record Request(int Take = 50) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ChildProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(WalletLedgerResponse Ledger);
}
