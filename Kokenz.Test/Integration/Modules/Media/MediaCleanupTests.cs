using Azure.Storage.Blobs;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Modules.Media.Domain.Model;
using Kokenz.Web.Modules.Media.Options;
using Kokenz.Web.Modules.Media.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Integration.Modules.Media;

[Collection("Seeder")]
public sealed class MediaCleanupTests
{
    private readonly TestFixture _fixture;

    public MediaCleanupTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CleanupRemovesOldUnattachedAssetsAndPreservesAttached()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var container = scope.ServiceProvider.GetRequiredService<BlobContainerClient>();

        var oldCutoff = DateTimeOffset.UtcNow.AddDays(-5);
        var recentCutoff = DateTimeOffset.UtcNow.AddHours(-1);

        var oldUnattached = CreateAsset("cleanup-old");
        var oldAttached = CreateAsset("cleanup-attached");
        oldAttached.MarkAttached(DateTimeOffset.UtcNow.AddMinutes(-10));
        var recentUnattached = CreateAsset("cleanup-recent");

        await container.CreateIfNotExistsAsync();
        await UploadBlobAsync(container, oldUnattached.BlobName);
        await UploadBlobAsync(container, oldAttached.BlobName);
        await UploadBlobAsync(container, recentUnattached.BlobName);

        db.MediaAssets.AddRange(oldUnattached, oldAttached, recentUnattached);
        await db.SaveChangesAsync();

        SetCreatedOn(db, oldUnattached, oldCutoff);
        SetCreatedOn(db, oldAttached, oldCutoff);
        SetCreatedOn(db, recentUnattached, recentCutoff);
        await db.SaveChangesAsync();

        var options = Options.Create(new MediaCleanupOptions
        {
            Enabled = true,
            UnattachedRetentionDays = 1,
            BatchSize = 10,
            MaxBatchesPerRun = 1
        });
        var processor = new MediaCleanupProcessor(db, container, options, NullLogger<MediaCleanupProcessor>.Instance);

        try
        {
            var result = await processor.ExecuteAsync(CancellationToken.None);

            result.DeletedCount.ShouldBe(1);
            result.SkippedCount.ShouldBe(0);

            (await db.MediaAssets.AsNoTracking().AnyAsync(asset => asset.Id == oldUnattached.Id))
                .ShouldBeFalse();
            (await db.MediaAssets.AsNoTracking().AnyAsync(asset => asset.Id == oldAttached.Id))
                .ShouldBeTrue();
            (await db.MediaAssets.AsNoTracking().AnyAsync(asset => asset.Id == recentUnattached.Id))
                .ShouldBeTrue();

            (await container.GetBlobClient(oldUnattached.BlobName).ExistsAsync()).Value.ShouldBeFalse();
            (await container.GetBlobClient(oldAttached.BlobName).ExistsAsync()).Value.ShouldBeTrue();
            (await container.GetBlobClient(recentUnattached.BlobName).ExistsAsync()).Value.ShouldBeTrue();
        }
        finally
        {
            await CleanupAsync(db, container, oldUnattached.Id);
            await CleanupAsync(db, container, oldAttached.Id);
            await CleanupAsync(db, container, recentUnattached.Id);
        }
    }

    private static MediaAsset CreateAsset(string prefix)
    {
        var id = Guid.NewGuid();
        var blobName = $"{prefix}-{id:N}.png";
        return MediaAsset.Create(id, blobName, $"{prefix}.png", "image/png", 4);
    }

    private static void SetCreatedOn(AppDb db, MediaAsset asset, DateTimeOffset createdOn)
    {
        var entry = db.Entry(asset);
        entry.Property(x => x.CreatedOn).CurrentValue = createdOn;
        entry.Property(x => x.CreatedOn).IsModified = true;
    }

    private static async Task UploadBlobAsync(BlobContainerClient container, string blobName)
    {
        await using var stream = new MemoryStream(new byte[] { 0x6C, 0x65, 0x67, 0x6F });
        await container.GetBlobClient(blobName).UploadAsync(stream, overwrite: true);
    }

    private static async Task CleanupAsync(AppDb db, BlobContainerClient container, Guid assetId)
    {
        var asset = await db.MediaAssets.SingleOrDefaultAsync(candidate => candidate.Id == assetId);
        if (asset is null)
        {
            return;
        }

        await container.DeleteBlobIfExistsAsync(asset.BlobName);
        db.MediaAssets.Remove(asset);
        await db.SaveChangesAsync();
    }
}
