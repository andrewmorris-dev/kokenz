using Kokenz.Web.Modules.Media.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Media.Domain.Model;

public sealed class MediaAsset : EntityWithAudit<Guid>
{
    public string BlobName { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public DateTimeOffset? AttachedOn { get; private set; }

    public static MediaAsset Create(Guid id, string blobName, string fileName, string contentType, long sizeBytes)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Media asset id is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(blobName))
        {
            throw new ArgumentException("Blob name is required.", nameof(blobName));
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name is required.", nameof(fileName));
        }

        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("Content type is required.", nameof(contentType));
        }

        if (sizeBytes <= 0)
        {
            throw new ArgumentException("File size must be greater than 0.", nameof(sizeBytes));
        }

        var trimmedBlobName = blobName.Trim();
        if (trimmedBlobName.Length > Rules.BlobNameMaxLength)
        {
            throw new ArgumentException($"Blob name cannot exceed {Rules.BlobNameMaxLength} characters.", nameof(blobName));
        }

        var trimmedFileName = fileName.Trim();
        if (trimmedFileName.Length > Rules.FileNameMaxLength)
        {
            throw new ArgumentException($"File name cannot exceed {Rules.FileNameMaxLength} characters.", nameof(fileName));
        }

        var trimmedContentType = contentType.Trim();
        if (trimmedContentType.Length > Rules.ContentTypeMaxLength)
        {
            throw new ArgumentException($"Content type cannot exceed {Rules.ContentTypeMaxLength} characters.", nameof(contentType));
        }

        var asset = new MediaAsset
        {
            Id = id,
            BlobName = trimmedBlobName,
            FileName = trimmedFileName,
            ContentType = trimmedContentType,
            SizeBytes = sizeBytes
        };

        asset.AddEvent(new MediaAssetUploaded(asset.Id, asset.FileName, asset.ContentType, asset.SizeBytes));

        return asset;
    }

    public void MarkAttached(DateTimeOffset attachedOn)
    {
        if (attachedOn == default)
        {
            throw new ArgumentException("AttachedOn must be a valid timestamp.", nameof(attachedOn));
        }

        AttachedOn = attachedOn;
    }

    public void ClearAttachment()
    {
        AttachedOn = null;
    }

    public static class Rules
    {
        public const int BlobNameMaxLength = 512;
        public const int FileNameMaxLength = 256;
        public const int ContentTypeMaxLength = 128;
    }
}
