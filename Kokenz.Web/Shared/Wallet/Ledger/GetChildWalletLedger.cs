using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Wallet.Ledger;

/// <summary>
/// Defines the shared request/response contract for loading a child's wallet ledger (parent-only).
/// </summary>
public class GetChildWalletLedger
{
    public sealed record Request(Guid ChildProfileId, int Take = 50) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(WalletLedgerResponse Ledger);
}
