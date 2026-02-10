using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Wallet.Redemptions;

public class GetChildRedemptions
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

    public sealed record Response(IReadOnlyList<WalletRedemptionItem> Redemptions);
}

