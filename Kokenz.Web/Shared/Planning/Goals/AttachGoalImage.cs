namespace Kokenz.Web.Shared.Planning.Goals;

public class AttachGoalImage
{
    public record Request(Guid MediaAssetId);

    public record Response(Guid GoalId, Guid MediaAssetId);
}
