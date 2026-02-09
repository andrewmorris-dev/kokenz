namespace Kokenz.Shared.App.Goals;

public sealed record GoalSummaryModel(
    Guid GoalId,
    string Name,
    Guid? ImageAssetId,
    string? ImageDownloadUrl);

