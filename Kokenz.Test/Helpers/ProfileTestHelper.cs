using System.Net;
using System.Net.Http.Json;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Shared.Auth.Profiles;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Kokenz.Test.Helpers;

public static class ProfileTestHelper
{
    public const string DefaultEmail = "parent@kokenz.local";
    public const string DefaultParentName = "Parent";
    public const string DefaultPin = "1234";
    public const string DefaultChildName = "Child";

    public static async Task EnsureTestUserAsync(TestFixture fixture, string email = DefaultEmail)
    {
        using var scope = fixture.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var user = await userManager.FindByIdAsync(TestAuthHandler.TestUserId.ToString());
        if (user is null)
        {
            user = new AppUser
            {
                Id = TestAuthHandler.TestUserId,
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = "Parent"
            };

            var result = await userManager.CreateAsync(user);
            result.Succeeded.ShouldBeTrue(result.Errors.FirstOrDefault()?.Description);
            return;
        }

        var changed = false;
        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = email;
            user.UserName = email;
            changed = true;
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            changed = true;
        }

        if (changed)
        {
            var update = await userManager.UpdateAsync(user);
            update.Succeeded.ShouldBeTrue(update.Errors.FirstOrDefault()?.Description);
        }
    }

    public static async Task<Guid> CreateParentProfileAsync(
        TestFixture fixture,
        HttpClient client,
        string name = DefaultParentName)
    {
        await EnsureTestUserAsync(fixture);

        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/parent",
            new CreateParentProfile.Request(name));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var payload = await response.Content.ReadFromJsonAsync<CreateParentProfile.Response>();
        payload.ShouldNotBeNull();
        return payload!.ProfileId;
    }

    public static async Task<Guid> CreateChildProfileAsync(
        TestFixture fixture,
        HttpClient client,
        string name = DefaultChildName)
    {
        await EnsureTestUserAsync(fixture);

        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/children",
            new CreateChildProfile.Request(name));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        var payload = await response.Content.ReadFromJsonAsync<CreateChildProfile.Response>();
        payload.ShouldNotBeNull();
        return payload!.ProfileId;
    }

    public static async Task SetParentPinHashAsync(
        TestFixture fixture,
        Guid profileId,
        string pin = DefaultPin)
    {
        using var scope = fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<Profile>>();

        var profile = await db.Profiles.IgnoreQueryFilters()
            .SingleAsync(candidate => candidate.Id == profileId);

        var hash = hasher.HashPassword(profile, pin);
        var now = DateTimeOffset.UtcNow;

        var entry = db.Entry(profile);
        entry.Property(p => p.PinHash).CurrentValue = hash;
        entry.Property(p => p.PinFailedCount).CurrentValue = 0;
        entry.Property(p => p.PinLockoutEnd).CurrentValue = null;
        entry.Property(p => p.PinLastChangedOn).CurrentValue = now;

        await db.SaveChangesAsync();
    }

    public static async Task<string> SelectParentProfileAndAttachDeviceSessionAsync(
        HttpClient client,
        Guid profileId,
        string pin = DefaultPin)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/select",
            new SelectProfile.Request(profileId, pin));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<SelectProfile.Response>();
        payload.ShouldNotBeNull();

        payload!.ProfileId.ShouldBe(profileId);
        payload.ProfileType.ShouldBe("parent");
        payload.DeviceSessionToken.ShouldNotBeNullOrWhiteSpace();

        client.DefaultRequestHeaders.Remove(DeviceSessionToken.Header.Name);
        client.DefaultRequestHeaders.Add(DeviceSessionToken.Header.Name, payload.DeviceSessionToken);

        return payload.DeviceSessionToken;
    }

    public static async Task<string> SelectChildProfileAndAttachDeviceSessionAsync(
        HttpClient client,
        Guid profileId)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/select",
            new SelectProfile.Request(profileId, null));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<SelectProfile.Response>();
        payload.ShouldNotBeNull();

        payload!.ProfileId.ShouldBe(profileId);
        payload.ProfileType.ShouldBe("child");
        payload.DeviceSessionToken.ShouldNotBeNullOrWhiteSpace();

        client.DefaultRequestHeaders.Remove(DeviceSessionToken.Header.Name);
        client.DefaultRequestHeaders.Add(DeviceSessionToken.Header.Name, payload.DeviceSessionToken);

        return payload.DeviceSessionToken;
    }
}

