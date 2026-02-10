using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Wallet.Redemptions;

/// <summary>
/// Shared in-process contract for redeeming a goal (child-side).
/// </summary>
/// <remarks>
/// This contract is intended for Gateway orchestration, where goal details are resolved from the Planning module
/// and passed to the Wallet module in-process.
/// </remarks>
public class RedeemGoal
{
    public sealed record Request(
        Guid GoalId,
        string GoalName,
        int GoalTokenCost,
        bool RedemptionRequiresApproval) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ChildProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(WalletRedemptionResponse Redemption);
}

