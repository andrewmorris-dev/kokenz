using System.Net;
using Kokenz.Shared.App.Profiles;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Integration.Modules.Gateway;

[Collection("Seeder")]
public sealed class ProfileSelectionGatewayTests
{
    private readonly TestFixture _fixture;

    public ProfileSelectionGatewayTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SelectProfileSetsDeviceSessionCookieAndRedirects()
    {
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);

        var setupClient = _fixture.CreateClient();
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(
            _fixture,
            setupClient,
            $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");

        var client = _fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        try
        {
            using var content = new FormUrlEncodedContent(new Dictionary<string, string?>
            {
                ["selectionPath"] = "/profiles",
                ["returnUrl"] = "/pricing",
                ["profileId"] = parentProfileId.ToString("D"),
                ["pin"] = "1234"
            });

            var response = await client.PostAsync("/api/gateway/profiles/select", content);

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            response.Headers.Location.ShouldNotBeNull();
            response.Headers.Location!.ToString().ShouldEndWith("/pricing");

            response.Headers.TryGetValues("Set-Cookie", out var setCookieValues).ShouldBeTrue();
            var setCookie = string.Join("\n", setCookieValues!);
            setCookie.ShouldContain($"{DeviceSessionToken.Cookie.Name}=");

            var lowered = setCookie.ToLowerInvariant();
            lowered.ShouldContain("httponly");
            lowered.ShouldContain("samesite=lax");
        }
        finally
        {
            await CleanupProfileAsync(parentProfileId);
            await CleanupDeviceSessionsAsync(TestAuthHandler.TestUserId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task MissingPinRedirectsWithPinRequiredError()
    {
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);

        var setupClient = _fixture.CreateClient();
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(
            _fixture,
            setupClient,
            $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");

        var client = _fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        try
        {
            using var content = new FormUrlEncodedContent(new Dictionary<string, string?>
            {
                ["selectionPath"] = "/profiles",
                ["returnUrl"] = "/pricing",
                ["profileId"] = parentProfileId.ToString("D")
                // pin omitted
            });

            var response = await client.PostAsync("/api/gateway/profiles/select", content);

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            response.Headers.Location.ShouldNotBeNull();
            var location = response.Headers.Location!.ToString();
            location.ShouldContain("/profiles");
            location.ShouldContain($"error={ProfileSelectionErrors.PinRequired}");
            location.ShouldContain("profileId=");
            location.ShouldContain("returnUrl=");
        }
        finally
        {
            await CleanupProfileAsync(parentProfileId);
            await CleanupDeviceSessionsAsync(TestAuthHandler.TestUserId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task InvalidPinRedirectsWithPinInvalidError()
    {
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);

        var setupClient = _fixture.CreateClient();
        var parentProfileId = await ProfileTestHelper.CreateParentProfileAsync(
            _fixture,
            setupClient,
            $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, parentProfileId, "1234");

        var client = _fixture.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        try
        {
            using var content = new FormUrlEncodedContent(new Dictionary<string, string?>
            {
                ["selectionPath"] = "/profiles",
                ["returnUrl"] = "/pricing",
                ["profileId"] = parentProfileId.ToString("D"),
                ["pin"] = "0000"
            });

            var response = await client.PostAsync("/api/gateway/profiles/select", content);

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            response.Headers.Location.ShouldNotBeNull();
            var location = response.Headers.Location!.ToString();
            location.ShouldContain("/profiles");
            location.ShouldContain($"error={ProfileSelectionErrors.PinInvalid}");
            location.ShouldContain("profileId=");
        }
        finally
        {
            await CleanupProfileAsync(parentProfileId);
            await CleanupDeviceSessionsAsync(TestAuthHandler.TestUserId);
        }
    }

    private async Task CleanupProfileAsync(Guid profileId)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var profile = await db.Profiles.IgnoreQueryFilters()
            .SingleOrDefaultAsync(candidate => candidate.Id == profileId);

        if (profile is null)
        {
            return;
        }

        db.Profiles.Remove(profile);
        await db.SaveChangesAsync();
    }

    private async Task CleanupDeviceSessionsAsync(Guid userId)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var sessions = await db.DeviceSessions
            .Where(candidate => candidate.UserId == userId)
            .ToListAsync();

        if (sessions.Count == 0)
        {
            return;
        }

        db.DeviceSessions.RemoveRange(sessions);
        await db.SaveChangesAsync();
    }
}

