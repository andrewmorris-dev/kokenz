using System.Net;
using System.Net.Http.Json;
using System.Linq;
using Kokenz.Shared.App.Wallet;
using Kokenz.Shared.Results;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Kokenz.Test.Integration.Modules.Gateway;

[Collection("Seeder")]
public sealed class WalletReconcileGatewayDisabledTests
{
    private readonly TestFixture _fixture;

    public WalletReconcileGatewayDisabledTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ReconcileEndpoint_ReturnsNotFound_WhenMaintenanceToolIsDisabled()
    {
        var client = _fixture.CreateClient();

        var response = await client.PostAsync(
            $"/api/gateway/wallet/children/{Guid.CreateVersion7():D}/reconcile-balance",
            content: null);

        // When this endpoint is not mapped, ASP.NET can respond with either 404 or 405
        // depending on other route templates present in the pipeline.
        response.StatusCode.ShouldBeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
    }
}

[Collection("WalletReconcileEnabled")]
public sealed class WalletReconcileGatewayEnabledTests
{
    private readonly WalletReconcileEnabledFixture _fixture;

    public WalletReconcileGatewayEnabledTests(WalletReconcileEnabledFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ReconcileEndpoint_RequiresAdminRole()
    {
        var client = _fixture.CreateClient();

        await ProfileTestHelper.EnsureTestUserAsync(_fixture);
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, ProfileTestHelper.DefaultPin);
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, ProfileTestHelper.DefaultPin);
        var childProfileId = await ProfileTestHelper.CreateChildProfileAsync(_fixture, client, $"Child {Guid.NewGuid():N}");

        try
        {
            var response = await client.PostAsync(
                $"/api/gateway/wallet/children/{childProfileId:D}/reconcile-balance",
                content: null);

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            await CleanupProfilesAsync(childProfileId, parentProfileId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ReconcileEndpoint_ReturnsSuccess_ForAdminParentWithActiveProfile()
    {
        var client = _fixture.CreateAdminClient();

        await ProfileTestHelper.EnsureTestUserAsync(_fixture);
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, ProfileTestHelper.DefaultPin);
        await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, parentProfileId, ProfileTestHelper.DefaultPin);
        var childProfileId = await ProfileTestHelper.CreateChildProfileAsync(_fixture, client, $"Child {Guid.NewGuid():N}");

        try
        {
            var response = await client.PostAsync(
                $"/api/gateway/wallet/children/{childProfileId:D}/reconcile-balance",
                content: null);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            var result = await response.Content.ReadFromJsonAsync<Result<WalletBalanceReconciliationModel>>();
            result.ShouldNotBeNull();
            result!.IsSuccess.ShouldBeTrue();
            result.Value.ShouldNotBeNull();
            result.Value!.ChildProfileId.ShouldBe(childProfileId);
        }
        finally
        {
            await CleanupProfilesAsync(childProfileId, parentProfileId);
        }
    }

    private async Task CleanupProfilesAsync(params Guid[] profileIds)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        foreach (var profileId in profileIds.Distinct())
        {
            var profile = await db.Profiles.IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == profileId);

            if (profile is not null)
            {
                db.Profiles.Remove(profile);
            }
        }

        await db.SaveChangesAsync();
    }
}
