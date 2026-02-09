using Kokenz.Shared.Results;

namespace Kokenz.Web.Client.Services;

/// <summary>
/// UI-facing service for creating goals (optionally with an image).
/// </summary>
/// <remarks>
/// In Interactive Server mode, calls are handled in-process by the Gateway implementation.
/// In Interactive WebAssembly mode, calls are routed over HTTP to <c>/api/gateway/*</c>.
/// </remarks>
public interface IGoalService
{
    /// <summary>
    /// Creates a new goal and optionally uploads/attaches an image.
    /// </summary>
    /// <param name="name">The goal name.</param>
    /// <param name="image">Optional image upload payload.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    /// <returns>
    /// A <see cref="Result{T}"/> that contains the goal id on success and image status information when an image is supplied.
    /// </returns>
    Task<Result<GoalCreateResponse>> Create(string name, GoalImageUpload? image, CancellationToken cancellationToken = default);
}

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

/// <summary>
/// Represents an image upload supplied as part of goal creation.
/// </summary>
/// <param name="FileName">The original filename.</param>
/// <param name="ContentType">The MIME content type, or <c>application/octet-stream</c> when unknown.</param>
/// <param name="Content">A readable stream containing the image content. If seekable, it may be rewound to position 0.</param>
/// <param name="Length">The content length in bytes.</param>
public sealed record GoalImageUpload(string FileName, string ContentType, Stream Content, long Length);

/// <summary>
/// Indicates the outcome of the optional image workflow during goal creation.
/// </summary>
public enum GoalImageStatus
{
    /// <summary>
    /// No image was supplied.
    /// </summary>
    None = 0,
    /// <summary>
    /// The image was uploaded successfully, but it has not necessarily been attached to the goal.
    /// </summary>
    Uploaded = 1,
    /// <summary>
    /// The image was uploaded and attached to the goal successfully.
    /// </summary>
    Attached = 2,
    /// <summary>
    /// The image workflow failed (upload and/or attach).
    /// </summary>
    Failed = 3
}
