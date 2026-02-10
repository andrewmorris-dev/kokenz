namespace Kokenz.Shared.App.Goals;

/// <summary>
/// Summary information for a goal used in list views.
/// </summary>
/// <param name="GoalId">The goal identifier.</param>
/// <param name="Name">The goal name.</param>
/// <param name="ImageAssetId">The associated image asset id, if one exists.</param>
/// <param name="ImageDownloadUrl">A download URL for the image, when available.</param>
/// <param name="TokenCost">The token cost required to redeem the goal.</param>
/// <param name="RedemptionRequiresApproval">Whether parent approval is required to redeem the goal.</param>
public sealed record GoalSummaryModel(
    Guid GoalId,
    string Name,
    Guid? ImageAssetId,
    string? ImageDownloadUrl,
    int TokenCost,
    bool RedemptionRequiresApproval);
