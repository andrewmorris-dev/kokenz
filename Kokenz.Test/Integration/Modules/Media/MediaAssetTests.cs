using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Storage.Blobs;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Modules.Media.Options;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Shared.Media.Assets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SharedMediaAssetUploaded = Kokenz.Web.Shared.Media.Assets.Events.MediaAssetUploaded;

namespace Kokenz.Test.Integration.Modules.Media;

[Collection("Seeder")]
public sealed class MediaAssetTests
{
    private readonly TestFixture _fixture;

    public MediaAssetTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UploadStoresAssetAndAllowsDownload()
    {
        var client = _fixture.CreateClient();
        var payload = new byte[] { 0x6C, 0x65, 0x67, 0x6F };

        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "lego.png");

        Guid assetId = Guid.Empty;
        long? outboxMessageId = null;

        try
        {
            var response = await client.PostAsync("/api/media/assets", form);
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            var result = await response.Content.ReadFromJsonAsync<UploadAsset.Response>();
            result.ShouldNotBeNull();

            assetId = result!.Id;
            assetId.ShouldNotBe(Guid.Empty);
            result.FileName.ShouldBe("lego.png");
            result.ContentType.ShouldBe("image/png");
            result.SizeBytes.ShouldBe(payload.Length);
            result.DownloadUrl.ShouldNotBeNullOrWhiteSpace();

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var asset = await db.MediaAssets.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == assetId);
            var outboxType = OutboxEventName.Resolve(typeof(SharedMediaAssetUploaded));
            var outboxMessages = await db.OutboxMessages.AsNoTracking()
                .Where(message => message.MessageType == outboxType)
                .OrderByDescending(message => message.Id)
                .ToListAsync();

            SharedMediaAssetUploaded? integrationEvent = null;
            foreach (var message in outboxMessages)
            {
                var parsed = JsonSerializer.Deserialize<SharedMediaAssetUploaded>(
                    message.PayloadJson,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
                if (parsed?.AssetId == assetId)
                {
                    integrationEvent = parsed;
                    outboxMessageId = message.Id;
                    break;
                }
            }

            integrationEvent.ShouldNotBeNull();
            integrationEvent!.AssetId.ShouldBe(assetId);

            var downloadResponse = await client.GetAsync(result.DownloadUrl);
            downloadResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
            downloadResponse.Content.Headers.ContentType?.MediaType.ShouldBe("image/png");

            var downloadBytes = await downloadResponse.Content.ReadAsByteArrayAsync();
            downloadBytes.ShouldBe(payload);
        }
        finally
        {
            if (assetId != Guid.Empty)
            {
                using var scope = _fixture.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var container = scope.ServiceProvider.GetRequiredService<BlobContainerClient>();

                var asset = await db.MediaAssets.SingleOrDefaultAsync(candidate => candidate.Id == assetId);
                if (asset is not null)
                {
                    await container.DeleteBlobIfExistsAsync(asset.BlobName);
                    db.MediaAssets.Remove(asset);
                }

                if (outboxMessageId.HasValue)
                {
                    var message = await db.OutboxMessages.SingleOrDefaultAsync(candidate => candidate.Id == outboxMessageId.Value);
                    if (message is not null)
                    {
                        db.OutboxMessages.Remove(message);
                    }
                }

                await db.SaveChangesAsync();
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UploadRejectsDisallowedContentType()
    {
        var client = _fixture.CreateClient();
        var payload = new byte[] { 0x6C, 0x65, 0x67, 0x6F };
        var fileName = $"blocked-{Guid.NewGuid():N}.bin";

        using var scope = _fixture.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<MediaOptions>>();
        options.Value.AllowedContentTypes.ShouldNotBeNull();
        options.Value.AllowedContentTypes.Length.ShouldBeGreaterThan(0);

        var disallowedType = options.Value.AllowedContentTypes.Contains("application/pdf", StringComparer.OrdinalIgnoreCase)
            ? "application/x-invalid"
            : "application/pdf";

        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(disallowedType);
        form.Add(fileContent, "file", fileName);

        var response = await client.PostAsync("/api/media/assets", form);
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("File content type is not allowed.");

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var exists = await db.MediaAssets.AsNoTracking()
            .AnyAsync(candidate => candidate.FileName == fileName);
        exists.ShouldBeFalse();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UploadRejectsOversizedFile()
    {
        var client = _fixture.CreateClient();

        using var scope = _fixture.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<MediaOptions>>();
        options.Value.MaxUploadBytes.ShouldBeGreaterThan(0);
        options.Value.MaxUploadBytes.ShouldBeLessThan(int.MaxValue);

        var maxBytes = (int)options.Value.MaxUploadBytes;
        var payload = new byte[maxBytes + 1];
        var fileName = $"oversize-{Guid.NewGuid():N}.png";

        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", fileName);

        var response = await client.PostAsync("/api/media/assets", form);
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain($"File exceeds the {options.Value.MaxUploadBytes} byte upload limit.");

        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var exists = await db.MediaAssets.AsNoTracking()
            .AnyAsync(candidate => candidate.FileName == fileName);
        exists.ShouldBeFalse();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UploadRejectsEmptyFile()
    {
        var client = _fixture.CreateClient();
        var fileName = $"empty-{Guid.NewGuid():N}.png";

        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(Array.Empty<byte>());
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", fileName);

        var response = await client.PostAsync("/api/media/assets", form);
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var body = await response.Content.ReadAsStringAsync();
        body.ShouldContain("File is empty.");

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var exists = await db.MediaAssets.AsNoTracking()
            .AnyAsync(candidate => candidate.FileName == fileName);
        exists.ShouldBeFalse();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UploadAcceptsMaxUploadBytes()
    {
        var client = _fixture.CreateClient();

        using var scope = _fixture.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<MediaOptions>>();
        options.Value.MaxUploadBytes.ShouldBeGreaterThan(0);
        options.Value.MaxUploadBytes.ShouldBeLessThan(int.MaxValue);

        var maxBytes = (int)options.Value.MaxUploadBytes;
        var payload = new byte[maxBytes];
        var fileName = $"max-{Guid.NewGuid():N}.png";

        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", fileName);

        Guid assetId = Guid.Empty;

        try
        {
            var response = await client.PostAsync("/api/media/assets", form);
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            var result = await response.Content.ReadFromJsonAsync<UploadAsset.Response>();
            result.ShouldNotBeNull();
            result!.SizeBytes.ShouldBe(payload.Length);
            result.FileName.ShouldBe(fileName);

            assetId = result.Id;
        }
        finally
        {
            if (assetId != Guid.Empty)
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var container = scope.ServiceProvider.GetRequiredService<BlobContainerClient>();

                var asset = await db.MediaAssets.SingleOrDefaultAsync(candidate => candidate.Id == assetId);
                if (asset is not null)
                {
                    await container.DeleteBlobIfExistsAsync(asset.BlobName);
                    db.MediaAssets.Remove(asset);
                    await db.SaveChangesAsync();
                }
            }
        }
    }
}
