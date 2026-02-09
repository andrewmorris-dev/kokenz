namespace Kokenz.Shared.App.Goals;

/// <summary>
/// Represents an image upload supplied as part of goal creation.
/// </summary>
/// <param name="FileName">The original filename.</param>
/// <param name="ContentType">The MIME content type, or <c>application/octet-stream</c> when unknown.</param>
/// <param name="Content">A readable stream containing the image content. If seekable, it may be rewound to position 0.</param>
/// <param name="Length">The content length in bytes.</param>
public sealed record GoalImageUpload(string FileName, string ContentType, Stream Content, long Length);
