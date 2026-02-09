namespace Kokenz.Shared.App.Goals;

/// <summary>
/// Result payload returned when a goal is created.
/// </summary>
/// <param name="GoalId">The id of the created goal.</param>
/// <param name="MediaAssetId">The id of the uploaded media asset when an image is provided; otherwise <c>null</c>.</param>
/// <param name="MediaDownloadUrl">A download URL for the uploaded media asset, when available.</param>
/// <param name="ImageStatus">The status of the image workflow.</param>
/// <param name="ImageError">A user-facing error message when image upload or attach fails; otherwise <c>null</c>.</param>
public sealed record GoalCreateResponse(
    Guid GoalId,
    Guid? MediaAssetId,
    string? MediaDownloadUrl,
    GoalImageStatus ImageStatus,
    string? ImageError);
