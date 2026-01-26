using Azure.Storage.Blobs;
using Kokenz.Web.Modules.Media.Data;
using Kokenz.Web.Modules.Media.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Kokenz.Web.Modules.Media.Services;

public sealed class MediaCleanupProcessor
{
    private readonly IModuleDb _db;
    private readonly BlobContainerClient _container;
    private readonly MediaCleanupOptions _options;
    private readonly ILogger<MediaCleanupProcessor> _logger;

    public MediaCleanupProcessor(
        IModuleDb db,
        BlobContainerClient container,
        IOptions<MediaCleanupOptions> optionsAccessor,
        ILogger<MediaCleanupProcessor> logger)
    {
        _db = db;
        _container = container;
        _options = optionsAccessor?.Value ?? new MediaCleanupOptions();
        _logger = logger;
    }

    public async Task<MediaCleanupResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            if (_logger.IsEnabled(LogLevel.Debug))
            {
                _logger.LogDebug("Media cleanup is disabled.");
            }
            return new MediaCleanupResult(0, 0);
        }

        if (_options.UnattachedRetentionDays <= 0 || _options.BatchSize <= 0 || _options.MaxBatchesPerRun <= 0)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning("Media cleanup skipped because configuration is invalid.");
            }
            return new MediaCleanupResult(0, 0);
        }

        await _container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var cutoff = DateTimeOffset.UtcNow.AddDays(-_options.UnattachedRetentionDays);
        var deleted = 0;
        var skipped = 0;

        for (var batch = 0; batch < _options.MaxBatchesPerRun; batch++)
        {
            var candidates = await _db.MediaAssets
                .Where(asset => asset.AttachedOn == null && asset.CreatedOn < cutoff)
                .OrderBy(asset => asset.CreatedOn)
                .Take(_options.BatchSize)
                .ToListAsync(cancellationToken);

            if (candidates.Count == 0)
            {
                break;
            }

            foreach (var asset in candidates)
            {
                try
                {
                    await _container.DeleteBlobIfExistsAsync(asset.BlobName, cancellationToken: cancellationToken);
                    _db.MediaAssets.Remove(asset);
                    deleted++;
                }
                catch (Exception ex)
                {
                    skipped++;
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(ex, "Failed to clean media asset {AssetId} ({BlobName}).", asset.Id, asset.BlobName);
                    }
                }
            }

            await _db.SaveChangesAsync(cancellationToken);

            if (candidates.Count < _options.BatchSize)
            {
                break;
            }
        }

        return new MediaCleanupResult(deleted, skipped);
    }
}

public sealed record MediaCleanupResult(int DeletedCount, int SkippedCount)
{
    public int TotalProcessed => DeletedCount + SkippedCount;
}
