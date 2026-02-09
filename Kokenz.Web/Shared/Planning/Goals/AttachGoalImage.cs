namespace Kokenz.Web.Shared.Planning.Goals;

/// <summary>
/// Defines the shared request/response contract for attaching an image to an existing goal.
/// </summary>
public class AttachGoalImage
{
    /// <summary>
    /// Request to attach an image to a goal.
    /// </summary>
    /// <param name="MediaAssetId">The id of the media asset to associate as the goal image.</param>
    public record Request(Guid MediaAssetId);

    /// <summary>
    /// Result of a successful attach operation.
    /// </summary>
    /// <param name="GoalId">The id of the goal that was updated.</param>
    /// <param name="MediaAssetId">The id of the media asset now associated as the goal image.</param>
    public record Response(Guid GoalId, Guid MediaAssetId);
}
