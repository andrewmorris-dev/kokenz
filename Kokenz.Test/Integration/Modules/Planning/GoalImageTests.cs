using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Azure.Storage.Blobs;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Shared.Media.Assets;
using Kokenz.Web.Shared.Planning.Goals;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SharedGoalImageAttached = Kokenz.Web.Shared.Planning.Goals.Events.GoalImageAttached;

namespace Kokenz.Test.Integration.Modules.Planning;

[Collection("Seeder")]
public sealed class GoalImageTests
{
    private readonly TestFixture _fixture;

    public GoalImageTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task AttachImageStoresReferenceAndEmitsOutboxEvent()
    {
        var client = _fixture.CreateClient();
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, "1234");

        var goalName = $"Trip {Guid.NewGuid():N}";
        var createGoalResponse = await client.PostAsJsonAsync("/api/planning/goals", new CreateGoal.Request(goalName));
        createGoalResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var createdGoal = await createGoalResponse.Content.ReadFromJsonAsync<CreateGoal.Response>();
        createdGoal.ShouldNotBeNull();
        var goalId = createdGoal!.Id;

        var payload = new byte[] { 0x6C, 0x65, 0x67, 0x6F };
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "lego.png");

        var uploadResponse = await client.PostAsync("/api/media/assets", form);
        uploadResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var uploadResult = await uploadResponse.Content.ReadFromJsonAsync<UploadAsset.Response>();
        uploadResult.ShouldNotBeNull();
        var assetId = uploadResult!.Id;

        long? outboxMessageId = null;

        try
        {
            var attachResponse = await client.PutAsJsonAsync(
                $"/api/planning/goals/{goalId:D}/image",
                new AttachGoalImage.Request(assetId));

            attachResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var attachResult = await attachResponse.Content.ReadFromJsonAsync<AttachGoalImage.Response>();
            attachResult.ShouldNotBeNull();
            attachResult!.GoalId.ShouldBe(goalId);
            attachResult.MediaAssetId.ShouldBe(assetId);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var goal = await db.Goals.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == goalId);
            goal.ImageAssetId.ShouldBe(assetId);

            var outboxType = OutboxEventName.Resolve(typeof(SharedGoalImageAttached));
            var outboxMessages = await db.OutboxMessages.AsNoTracking()
                .Where(message => message.MessageType == outboxType)
                .OrderByDescending(message => message.Id)
                .ToListAsync();

            SharedGoalImageAttached? integrationEvent = null;
            foreach (var message in outboxMessages)
            {
                var parsed = JsonSerializer.Deserialize<SharedGoalImageAttached>(
                    message.PayloadJson,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web));
                if (parsed?.GoalId == goalId && parsed.AssetId == assetId)
                {
                    integrationEvent = parsed;
                    outboxMessageId = message.Id;
                    break;
                }
            }

            integrationEvent.ShouldNotBeNull();
            integrationEvent!.GoalId.ShouldBe(goalId);
            integrationEvent.AssetId.ShouldBe(assetId);
        }
        finally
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

            var goal = await db.Goals.SingleOrDefaultAsync(candidate => candidate.Id == goalId);
            if (goal is not null)
            {
                db.Goals.Remove(goal);
            }

            var profile = await db.Profiles.IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == parentProfileId);
            if (profile is not null)
            {
                db.Profiles.Remove(profile);
            }

            await db.SaveChangesAsync();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ReplaceImageDetachesPreviousAsset()
    {
        var client = _fixture.CreateClient();
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, "1234");

        var goalName = $"Trip {Guid.NewGuid():N}";
        var createGoalResponse = await client.PostAsJsonAsync("/api/planning/goals", new CreateGoal.Request(goalName));
        createGoalResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

        var createdGoal = await createGoalResponse.Content.ReadFromJsonAsync<CreateGoal.Response>();
        createdGoal.ShouldNotBeNull();
        var goalId = createdGoal!.Id;

        var assetA = await UploadAssetAsync(client, "lego-a.png");
        var assetB = await UploadAssetAsync(client, "lego-b.png");

        try
        {
            var attachAResponse = await client.PutAsJsonAsync(
                $"/api/planning/goals/{goalId:D}/image",
                new AttachGoalImage.Request(assetA));
            attachAResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                await WaitForAttachmentAsync(db, assetA, shouldBeAttached: true, TimeSpan.FromSeconds(10));
            }

            var attachBResponse = await client.PutAsJsonAsync(
                $"/api/planning/goals/{goalId:D}/image",
                new AttachGoalImage.Request(assetB));
            attachBResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                await WaitForReplacementAsync(db, assetA, assetB, TimeSpan.FromSeconds(10));

                var goal = await db.Goals.AsNoTracking()
                    .SingleAsync(candidate => candidate.Id == goalId);
                goal.ImageAssetId.ShouldBe(assetB);
            }
        }
        finally
        {
            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var container = scope.ServiceProvider.GetRequiredService<BlobContainerClient>();

            await CleanupAssetAsync(db, container, assetA);
            await CleanupAssetAsync(db, container, assetB);

            var goal = await db.Goals.SingleOrDefaultAsync(candidate => candidate.Id == goalId);
            if (goal is not null)
            {
                db.Goals.Remove(goal);
            }

            var profile = await db.Profiles.IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == parentProfileId);
            if (profile is not null)
            {
                db.Profiles.Remove(profile);
            }

            await db.SaveChangesAsync();
        }
    }

    private static async Task<Guid> UploadAssetAsync(HttpClient client, string fileName)
    {
        var payload = new byte[] { 0x6C, 0x65, 0x67, 0x6F };
        using var form = new MultipartFormDataContent();
        using var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", fileName);

        var uploadResponse = await client.PostAsync("/api/media/assets", form);
        uploadResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

        var uploadResult = await uploadResponse.Content.ReadFromJsonAsync<UploadAsset.Response>();
        uploadResult.ShouldNotBeNull();

        return uploadResult!.Id;
    }

    private static async Task WaitForAttachmentAsync(AppDb db, Guid assetId, bool shouldBeAttached, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow.Add(timeout);
        while (DateTimeOffset.UtcNow < deadline)
        {
            var asset = await db.MediaAssets.AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.Id == assetId);
            if (asset is not null && (asset.AttachedOn is not null) == shouldBeAttached)
            {
                return;
            }

            await Task.Delay(200);
        }

        throw new TimeoutException($"Asset {assetId:D} did not reach attachment state {shouldBeAttached} in time.");
    }

    private static async Task WaitForReplacementAsync(AppDb db, Guid previousAssetId, Guid currentAssetId, TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow.Add(timeout);
        while (DateTimeOffset.UtcNow < deadline)
        {
            var assets = await db.MediaAssets.AsNoTracking()
                .Where(candidate => candidate.Id == previousAssetId || candidate.Id == currentAssetId)
                .ToListAsync();

            var previous = assets.SingleOrDefault(candidate => candidate.Id == previousAssetId);
            var current = assets.SingleOrDefault(candidate => candidate.Id == currentAssetId);

            if (previous is not null && current is not null &&
                previous.AttachedOn is null && current.AttachedOn is not null)
            {
                return;
            }

            await Task.Delay(200);
        }

        throw new TimeoutException("Timed out waiting for media attachment replacement.");
    }

    private static async Task CleanupAssetAsync(AppDb db, BlobContainerClient container, Guid assetId)
    {
        var asset = await db.MediaAssets.SingleOrDefaultAsync(candidate => candidate.Id == assetId);
        if (asset is null)
        {
            return;
        }

        await container.DeleteBlobIfExistsAsync(asset.BlobName);
        db.MediaAssets.Remove(asset);
    }
}
