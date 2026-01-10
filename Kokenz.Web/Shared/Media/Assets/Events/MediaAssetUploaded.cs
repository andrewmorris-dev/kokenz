using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Media.Assets.Events;

[OutboxEvent("media.assets.uploaded")]
public sealed record MediaAssetUploaded(
    Guid AssetId,
    string FileName,
    string ContentType,
    long SizeBytes,
    DateTimeOffset OccurredOn) : IOutboxEvent;
