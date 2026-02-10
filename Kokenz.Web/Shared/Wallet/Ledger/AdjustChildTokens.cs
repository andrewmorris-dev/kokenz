using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Wallet.Ledger;

/// <summary>
/// Defines the shared request/response contract for applying a manual token adjustment to a child wallet (parent-only).
/// </summary>
public class AdjustChildTokens
{
    public sealed record Request(
        Guid ChildProfileId,
        int Amount,
        string Reason,
        string? ReferenceType = null,
        Guid? ReferenceId = null) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(Guid LedgerEntryId, int Balance);
}
