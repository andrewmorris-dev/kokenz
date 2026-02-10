using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Wallet.Redemptions;

/// <summary>
/// Shared in-process contract for granting an approved redemption (parent-side).
/// </summary>
/// <remarks>
/// This is intended for Gateway orchestration so goal details can be resolved from the Planning module.
/// </remarks>
public class GrantGoalRedemption
{
    public sealed record Request(
        Guid ChildProfileId,
        Guid GoalId,
        string GoalName,
        int GoalTokenCost,
        bool RedemptionRequiresApproval,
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

