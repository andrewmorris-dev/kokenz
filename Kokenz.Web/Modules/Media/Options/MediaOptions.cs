namespace Kokenz.Web.Modules.Media.Options;

public sealed class MediaOptions
{
    public const string SectionName = "Media";
    public const string ContainerResourceName = "kokenz-storage";
    public const string ContainerName = "kokenz";
    public const string BlobPrefix = "media";
    public const long DefaultMaxUploadBytes = 5 * 1024 * 1024;

    public long MaxUploadBytes { get; init; } = DefaultMaxUploadBytes;

    public string[] AllowedContentTypes { get; init; } = DefaultAllowedContentTypes;

    public static readonly string[] DefaultAllowedContentTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp",
        "image/gif",
        "image/svg+xml"
    ];
}
