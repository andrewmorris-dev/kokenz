namespace Kokenz.Web.Shared.Planning.Goals;

/// <summary>
/// Defines the shared request/response contract for listing goals in the Planning module.
/// </summary>
public class GetGoals
{
    /// <summary>
    /// Request to list goals.
    /// </summary>
    public sealed record Request
    {
        public static readonly Request Instance = new();
    }

    /// <summary>
    /// A single goal item returned in a goals list.
    /// </summary>
    /// <param name="Id">The goal identifier.</param>
    /// <param name="Name">The goal name.</param>
    /// <param name="ImageAssetId">The attached image asset id, if one exists.</param>
    public sealed record GoalItem(
        Guid Id,
        string Name,
        Guid? ImageAssetId,
        int TokenCost,
        bool RedemptionRequiresApproval);

    /// <summary>
    /// Response containing the list of goals.
    /// </summary>
    /// <param name="Goals">The goals visible to the active household context.</param>
    public sealed record Response(IReadOnlyList<GoalItem> Goals);
}
