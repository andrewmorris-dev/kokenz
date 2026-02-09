using Kokenz.Shared.Results;

namespace Kokenz.Web.Client.Services;

public interface IGoalService
{
    Task<Result<GoalCreateResponse>> Create(string name, GoalImageUpload? image, CancellationToken cancellationToken = default);
}

public sealed record GoalCreateResponse(
    Guid GoalId,
    Guid? MediaAssetId,
    string? MediaDownloadUrl,
    GoalImageStatus ImageStatus,
    string? ImageError);

public sealed record GoalImageUpload(string FileName, string ContentType, Stream Content, long Length);

public enum GoalImageStatus
{
    None = 0,
    Uploaded = 1,
    Attached = 2,
    Failed = 3
}
