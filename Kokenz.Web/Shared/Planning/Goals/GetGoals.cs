namespace Kokenz.Web.Shared.Planning.Goals;

public class GetGoals
{
    public sealed record Request;

    public sealed record GoalItem(Guid Id, string Name, Guid? ImageAssetId);

    public sealed record Response(IReadOnlyList<GoalItem> Goals);
}

