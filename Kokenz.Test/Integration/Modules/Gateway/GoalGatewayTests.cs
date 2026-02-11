using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Storage.Blobs;
using Kokenz.Test.Helpers;
using Kokenz.Shared.Results;
using Kokenz.Shared.App.Goals;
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
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, "1234");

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

            var result = await response.Content.ReadFromJsonAsync<Result<GoalCreateResponse>>();
            result.ShouldNotBeNull();
            result!.IsSuccess.ShouldBeTrue();
            result.Value.ShouldNotBeNull();

            var value = result.Value!;
            goalId = value.GoalId;
            goalId.ShouldNotBe(Guid.Empty);
            value.ImageStatus.ShouldBe(GoalImageStatus.Attached);
            value.ImageError.ShouldBeNull();

            assetId = value.MediaAssetId;
            assetId.ShouldNotBeNull();
            value.MediaDownloadUrl.ShouldNotBeNullOrWhiteSpace();

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var goal = await db.Goals.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == goalId);
            goal.ImageAssetId.ShouldBe(assetId);
        }
        finally
        {
            await CleanupAsync(goalId, assetId);
            await CleanupProfileAsync(parentProfileId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreateGoalWithoutImageReturnsGoalOnly()
    {
        var client = _fixture.CreateClient();
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, "1234");

        var goalName = $"Trip {Guid.NewGuid():N}";

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(goalName), "name");

        Guid goalId = Guid.Empty;

        try
        {
            var response = await client.PostAsync("/api/gateway/goals", form);
            response.StatusCode.ShouldBe(HttpStatusCode.Created);

            var result = await response.Content.ReadFromJsonAsync<Result<GoalCreateResponse>>();
            result.ShouldNotBeNull();
            result!.IsSuccess.ShouldBeTrue();
            result.Value.ShouldNotBeNull();

            var value = result.Value!;
            goalId = value.GoalId;
            goalId.ShouldNotBe(Guid.Empty);
            value.ImageStatus.ShouldBe(GoalImageStatus.None);
            value.ImageError.ShouldBeNull();
            value.MediaAssetId.ShouldBeNull();

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var goal = await db.Goals.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == goalId);
            goal.ImageAssetId.ShouldBeNull();
        }
        finally
        {
            await CleanupAsync(goalId, null);
            await CleanupProfileAsync(parentProfileId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreateGoalWithInvalidImageStillCreatesGoal()
    {
        var client = _fixture.CreateClient();
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, "1234");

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

            var result = await response.Content.ReadFromJsonAsync<Result<GoalCreateResponse>>();
            result.ShouldNotBeNull();
            result!.IsSuccess.ShouldBeTrue();
            result.Value.ShouldNotBeNull();

            var value = result.Value!;
            goalId = value.GoalId;
            goalId.ShouldNotBe(Guid.Empty);
            value.ImageStatus.ShouldBe(GoalImageStatus.Failed);
            value.ImageError.ShouldNotBeNullOrWhiteSpace();
            value.MediaAssetId.ShouldBeNull();

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var goal = await db.Goals.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == goalId);
            goal.ImageAssetId.ShouldBeNull();
        }
        finally
        {
            await CleanupAsync(goalId, null);
            await CleanupProfileAsync(parentProfileId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GetGoalsReturnsCreatedGoal()
    {
        var client = _fixture.CreateClient();
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, "1234");

        var goalName = $"Trip {Guid.NewGuid():N}";

        using var createForm = new MultipartFormDataContent();
        createForm.Add(new StringContent(goalName), "name");

        Guid goalId = Guid.Empty;

        try
        {
            var createResponse = await client.PostAsync("/api/gateway/goals", createForm);
            createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

            var createResult = await createResponse.Content.ReadFromJsonAsync<Result<GoalCreateResponse>>();
            createResult.ShouldNotBeNull();
            createResult!.IsSuccess.ShouldBeTrue();
            createResult.Value.ShouldNotBeNull();

            goalId = createResult.Value!.GoalId;
            goalId.ShouldNotBe(Guid.Empty);

            var listResponse = await client.GetAsync("/api/gateway/goals");
            listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var listResult = await listResponse.Content.ReadFromJsonAsync<Result<GoalsPageModel>>();
            listResult.ShouldNotBeNull();
            listResult!.IsSuccess.ShouldBeTrue();
            listResult.Value.ShouldNotBeNull();

            listResult.Value!.Goals.Any(goal => goal.GoalId == goalId && goal.Name == goalName).ShouldBeTrue();
        }
        finally
        {
            await CleanupAsync(goalId, null);
            await CleanupProfileAsync(parentProfileId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GetGoalsIsAllowedForChildProfile()
    {
        var client = _fixture.CreateClient();
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, "1234");

        var childProfileId = await ProfileTestHelper.CreateChildProfileAsync(_fixture, client, $"Kid {Guid.NewGuid():N}");

        var goalName = $"Trip {Guid.NewGuid():N}";

        using var createForm = new MultipartFormDataContent();
        createForm.Add(new StringContent(goalName), "name");

        Guid goalId = Guid.Empty;

        try
        {
            var createResponse = await client.PostAsync("/api/gateway/goals", createForm);
            createResponse.StatusCode.ShouldBe(HttpStatusCode.Created);

            var createResult = await createResponse.Content.ReadFromJsonAsync<Result<GoalCreateResponse>>();
            createResult.ShouldNotBeNull();
            createResult!.IsSuccess.ShouldBeTrue();
            createResult.Value.ShouldNotBeNull();

            goalId = createResult.Value!.GoalId;
            goalId.ShouldNotBe(Guid.Empty);

            await ProfileTestHelper.SelectChildProfileAndAttachDeviceSessionAsync(client, childProfileId);

            var listResponse = await client.GetAsync("/api/gateway/goals");
            listResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var listResult = await listResponse.Content.ReadFromJsonAsync<Result<GoalsPageModel>>();
            listResult.ShouldNotBeNull();
            listResult!.IsSuccess.ShouldBeTrue();
            listResult.Value.ShouldNotBeNull();

            listResult.Value!.Goals.Any(goal => goal.GoalId == goalId && goal.Name == goalName).ShouldBeTrue();
        }
        finally
        {
            await CleanupAsync(goalId, null);
            await CleanupProfileAsync(childProfileId);
            await CleanupProfileAsync(parentProfileId);
        }
    }

    private async Task CleanupProfileAsync(Guid? profileId)
    {
        if (!profileId.HasValue || profileId.Value == Guid.Empty)
        {
            return;
        }

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var profile = await db.Profiles.IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == profileId.Value);

        if (profile is not null)
        {
            db.Profiles.Remove(profile);
            await db.SaveChangesAsync();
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
