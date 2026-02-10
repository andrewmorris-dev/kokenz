using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Wallet.Redemptions;

public class ApproveRedemption
{
    public sealed record Request(
        Guid RedemptionId,
        int? TokensToCharge = null,
        string? OverrideReason = null) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(WalletRedemptionResponse Redemption);
}

