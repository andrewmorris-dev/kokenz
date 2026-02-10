using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Planning.Goals;

/// <summary>
/// Defines the shared request/response contract for loading a single goal by id.
/// </summary>
public class GetGoalById
{
    /// <summary>
    /// Request to load a goal by id within the active household context.
    /// </summary>
    /// <remarks>
    /// This request is intended for Gateway orchestration and other in-process server calls.
    /// It is available to any authenticated profile (parent or child) with an active account.
    /// </remarks>
    public sealed record Request(Guid GoalId) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    /// <summary>
    /// Goal details returned for the requested goal.
    /// </summary>
    public sealed record GoalDetails(
        Guid GoalId,
        string Name,
        Guid? ImageAssetId,
        int TokenCost,
        bool RedemptionRequiresApproval);

    /// <summary>
    /// Response containing the loaded goal details.
    /// </summary>
    public sealed record Response(GoalDetails Goal);
}

