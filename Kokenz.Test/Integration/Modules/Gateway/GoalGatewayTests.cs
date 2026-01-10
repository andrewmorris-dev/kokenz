using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Storage.Blobs;
using Kokenz.Test.Helpers;
using Kokenz.Web.Client.Services;
using Kokenz.Web.Modules.Gateway.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Integration.Modules.Gateway;

[Collection("Seeder")]
public sealed class GoalGatewayTests
{
    private readonly TestFixture _fixture;

    public GoalGatewayTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreateGoalWithImageStoresGoalAndImage()
    {
        var client = _fixture.CreateClient();
        var goalName = $"Trip {Guid.NewGuid():N}";
        var payload = new byte[] { 0x6C, 0x65, 0x67, 0x6F };

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(goalName), "name");
        using var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "image", "lego.png");

        Guid goalId = Guid.Empty;
        Guid? assetId = null;

        try
        {
            var response = await client.PostAsync("/api/gateway/goals", form);
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            var result = await response.Content.ReadFromJsonAsync<GoalCreateResult>();
            result.ShouldNotBeNull();
            goalId = result!.GoalId;
            goalId.ShouldNotBe(Guid.Empty);
            result.ImageStatus.ShouldBe(GoalImageStatus.Attached);
            result.ImageError.ShouldBeNull();

            assetId = result.MediaAssetId;
            assetId.ShouldNotBeNull();
            result.MediaDownloadUrl.ShouldNotBeNullOrWhiteSpace();

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var goal = await db.Goals.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == goalId);
            goal.ImageAssetId.ShouldBe(assetId);
        }
        finally
        {
            await CleanupAsync(goalId, assetId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreateGoalWithoutImageReturnsGoalOnly()
    {
        var client = _fixture.CreateClient();
        var goalName = $"Trip {Guid.NewGuid():N}";

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(goalName), "name");

        Guid goalId = Guid.Empty;

        try
        {
            var response = await client.PostAsync("/api/gateway/goals", form);
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            var result = await response.Content.ReadFromJsonAsync<GoalCreateResult>();
            result.ShouldNotBeNull();
            goalId = result!.GoalId;
            goalId.ShouldNotBe(Guid.Empty);
            result.ImageStatus.ShouldBe(GoalImageStatus.None);
            result.ImageError.ShouldBeNull();
            result.MediaAssetId.ShouldBeNull();

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var goal = await db.Goals.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == goalId);
            goal.ImageAssetId.ShouldBeNull();
        }
        finally
        {
            await CleanupAsync(goalId, null);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreateGoalWithInvalidImageStillCreatesGoal()
    {
        var client = _fixture.CreateClient();
        var goalName = $"Trip {Guid.NewGuid():N}";
        var payload = new byte[] { 0x6C, 0x65, 0x67, 0x6F };

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(goalName), "name");
        using var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(fileContent, "image", "lego.pdf");

        Guid goalId = Guid.Empty;

        try
        {
            var response = await client.PostAsync("/api/gateway/goals", form);
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            var result = await response.Content.ReadFromJsonAsync<GoalCreateResult>();
            result.ShouldNotBeNull();
            goalId = result!.GoalId;
            goalId.ShouldNotBe(Guid.Empty);
            result.ImageStatus.ShouldBe(GoalImageStatus.Failed);
            result.ImageError.ShouldNotBeNullOrWhiteSpace();
            result.MediaAssetId.ShouldBeNull();

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var goal = await db.Goals.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == goalId);
            goal.ImageAssetId.ShouldBeNull();
        }
        finally
        {
            await CleanupAsync(goalId, null);
        }
    }

    private async Task CleanupAsync(Guid goalId, Guid? assetId)
    {
        if (goalId == Guid.Empty && assetId is null)
        {
            return;
        }

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var container = scope.ServiceProvider.GetRequiredService<BlobContainerClient>();

        if (assetId.HasValue)
        {
            var asset = await db.MediaAssets.SingleOrDefaultAsync(candidate => candidate.Id == assetId.Value);
            if (asset is not null)
            {
                await container.DeleteBlobIfExistsAsync(asset.BlobName);
                db.MediaAssets.Remove(asset);
            }
        }

        if (goalId != Guid.Empty)
        {
            var goal = await db.Goals.SingleOrDefaultAsync(candidate => candidate.Id == goalId);
            if (goal is not null)
            {
                db.Goals.Remove(goal);
            }
        }

        await db.SaveChangesAsync();
    }
}
