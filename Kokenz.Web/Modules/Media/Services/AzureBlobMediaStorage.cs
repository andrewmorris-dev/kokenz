using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Kokenz.Web.Modules.Media.Data;
using Kokenz.Web.Modules.Media.Domain.Model;
using Kokenz.Web.Modules.Media.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Media.Services;

public sealed class AzureBlobMediaStorage : IMediaStorage
{
    private const int MaxExtensionLength = 10;
    private readonly BlobContainerClient _container;
    private readonly IModuleDb _db;
    private readonly MediaOptions _options;
    private readonly HashSet<string> _allowedContentTypes;
    private readonly ILogger<AzureBlobMediaStorage> _logger;

    public AzureBlobMediaStorage(
        BlobContainerClient container,
        IModuleDb db,
        IOptions<MediaOptions> options,
        ILogger<AzureBlobMediaStorage> logger)
    {
        _container = container;
        _db = db;
        _options = options.Value;
        _logger = logger;
        _allowedContentTypes = new HashSet<string>(
            _options.AllowedContentTypes ?? Array.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
    }

    public async Task<MediaAsset> UploadAsync(IFormFile file, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(file);
        EnsureAllowed(file);

        try
        {
            await _container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

            var assetId = Guid.CreateVersion7();
            var safeFileName = string.IsNullOrWhiteSpace(file.FileName) ? "upload" : Path.GetFileName(file.FileName);
            var blobName = BuildBlobName(assetId, safeFileName);

            var blobClient = _container.GetBlobClient(blobName);
            var headers = new BlobHttpHeaders
            {
                ContentType = file.ContentType
            };

            await using var stream = file.OpenReadStream();
            await blobClient.UploadAsync(stream, new BlobUploadOptions { HttpHeaders = headers }, cancellationToken);

            var asset = MediaAsset.Create(assetId, blobName, safeFileName, file.ContentType, file.Length);
            _db.MediaAssets.Add(asset);

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
                throw;
            }

            return asset;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Error))
            {
                _logger.LogError(ex, "Media upload failed for {FileName}.", file.FileName);
            }
            throw;
        }
    }

    public async Task<MediaAssetDownload?> DownloadAsync(Guid id, CancellationToken cancellationToken)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Media asset id is required.", nameof(id));
        }

        var asset = await _db.MediaAssets
            .FirstOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (asset is null)
        {
            return null;
        }

        var blobClient = _container.GetBlobClient(asset.BlobName);
        if (!await blobClient.ExistsAsync(cancellationToken))
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(
                    "Media asset {MediaAssetId} blob {BlobName} was not found in storage.",
                    asset.Id,
                    asset.BlobName);
            }

            return null;
        }

        var response = await blobClient.DownloadStreamingAsync(cancellationToken: cancellationToken);
        return new MediaAssetDownload(asset, response.Value.Content);
    }

    private void EnsureAllowed(IFormFile file)
    {
        if (file.Length <= 0)
        {
            throw new ArgumentException("File is empty.", nameof(file));
        }

        if (file.Length > _options.MaxUploadBytes)
        {
            throw new ArgumentException(
                $"File exceeds the {_options.MaxUploadBytes} byte upload limit.",
                nameof(file));
        }

        if (_allowedContentTypes.Count > 0 && !_allowedContentTypes.Contains(file.ContentType))
        {
            throw new ArgumentException("File content type is not allowed.", nameof(file));
        }
    }

    private static string BuildBlobName(Guid id, string fileName)
    {
        var extension = Path.GetExtension(fileName);
        var blobName = IsSafeExtension(extension)
            ? string.Concat(id.ToString("N"), extension.ToLowerInvariant())
            : id.ToString("N");

        return $"{MediaOptions.BlobPrefix}/{blobName}";
    }

    private static bool IsSafeExtension(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
        {
            return false;
        }

        if (extension.Length > MaxExtensionLength + 1 || extension[0] != '.')
        {
            return false;
        }

        for (var i = 1; i < extension.Length; i++)
        {
            var c = extension[i];
            var isAlphaNum =
                (c >= 'A' && c <= 'Z') ||
                (c >= 'a' && c <= 'z') ||
                (c >= '0' && c <= '9');

            if (!isAlphaNum)
            {
                return false;
            }
        }

        return true;
    }
}
