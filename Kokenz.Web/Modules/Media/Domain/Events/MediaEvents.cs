using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Media.Domain.Events;

public sealed record MediaAssetUploaded(Guid AssetId, string FileName, string ContentType, long SizeBytes) : Event;
