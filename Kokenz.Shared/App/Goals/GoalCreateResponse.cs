namespace Kokenz.Shared.App.Goals;

public sealed record GoalCreateResponse(
    Guid GoalId,
    Guid? MediaAssetId,
    string? MediaDownloadUrl,
    GoalImageStatus ImageStatus,
    string? ImageError);

