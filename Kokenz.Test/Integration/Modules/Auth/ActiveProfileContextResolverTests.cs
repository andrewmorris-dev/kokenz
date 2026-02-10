using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Auth.Options;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Core.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Kokenz.Test.Integration.Modules.Auth;

[Collection("Seeder")]
public sealed class ActiveProfileContextResolverTests
{
    private readonly TestFixture _fixture;

    public ActiveProfileContextResolverTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ResolveReturnsContextAndExtendsParentVerifiedUntil()
    {
        var client = _fixture.CreateClient();
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);

        var profileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, profileId, "1234");
        var token = await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, profileId, "1234");

        Guid sessionId;
        DateTimeOffset seededUntil;
        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var session = await db.DeviceSessions
                .SingleAsync(candidate => candidate.UserId == TestAuthHandler.TestUserId && candidate.ActiveProfileId == profileId);

            sessionId = session.Id;
            seededUntil = DateTimeOffset.UtcNow.AddMinutes(1);

            // Force a shorter verification window so the resolver should extend it.
            db.Entry(session).Property(s => s.ParentVerifiedUntilUtc).CurrentValue = seededUntil;
            await db.SaveChangesAsync();
        }

        ActiveProfileContext? resolved;
        using (var scope = _fixture.Services.CreateScope())
        {
            var resolver = scope.ServiceProvider.GetRequiredService<IActiveProfileContextResolver>();
            resolved = await resolver.ResolveAsync(TestAuthHandler.TestUserId, token);
        }

         resolved.ShouldNotBeNull();
         resolved!.ProfileId.ShouldBe(profileId);
         resolved.HouseholdId.ShouldNotBe(Guid.Empty);
         resolved.IsParent.ShouldBeTrue();
         resolved.RequiresPin.ShouldBeTrue();
         resolved.ParentVerifiedUntilUtc.ShouldNotBeNull();
         resolved.ParentVerifiedUntilUtc!.Value.ShouldBeGreaterThan(seededUntil);

        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var session = await db.DeviceSessions.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == sessionId);

            session.ParentVerifiedUntilUtc.ShouldNotBeNull();
            session.ParentVerifiedUntilUtc!.Value.ShouldBeGreaterThan(seededUntil);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ResolveClearsSelectionWhenProfileIsInactive()
    {
        var client = _fixture.CreateClient();
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);

        var profileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, profileId, "1234");
        var token = await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, profileId, "1234");

        Guid sessionId;
        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var session = await db.DeviceSessions
                .SingleAsync(candidate => candidate.UserId == TestAuthHandler.TestUserId && candidate.ActiveProfileId == profileId);
            sessionId = session.Id;

            var profile = await db.Profiles.IgnoreQueryFilters()
                .SingleAsync(candidate => candidate.Id == profileId);
            profile.Deactivate(TestAuthHandler.TestUserId);
            await db.SaveChangesAsync();
        }

        using (var scope = _fixture.Services.CreateScope())
        {
            var resolver = scope.ServiceProvider.GetRequiredService<IActiveProfileContextResolver>();
            var resolved = await resolver.ResolveAsync(TestAuthHandler.TestUserId, token);
            resolved.ShouldBeNull();
        }

        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var session = await db.DeviceSessions.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == sessionId);

            session.ActiveProfileId.ShouldBeNull();
            session.ParentVerifiedUntilUtc.ShouldBeNull();
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ResolveRevokesSessionWhenInactiveBeyondTtl()
    {
        var client = _fixture.CreateClient();
        await ProfileTestHelper.EnsureTestUserAsync(_fixture);

        var profileId = await ProfileTestHelper.CreateParentProfileAsync(_fixture, client, $"Parent {Guid.NewGuid():N}");
        await ProfileTestHelper.SetParentPinHashAsync(_fixture, profileId, "1234");
        var token = await ProfileTestHelper.SelectParentProfileAndAttachDeviceSessionAsync(client, profileId, "1234");

        Guid sessionId;
        int ttlDays;
        using (var scope = _fixture.Services.CreateScope())
        {
            ttlDays = scope.ServiceProvider.GetRequiredService<IOptions<AuthOptions>>().Value.DeviceSession.CookieDays;
            ttlDays.ShouldBeGreaterThan(0);

            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var session = await db.DeviceSessions
                .SingleAsync(candidate => candidate.UserId == TestAuthHandler.TestUserId && candidate.ActiveProfileId == profileId);

            sessionId = session.Id;
            db.Entry(session).Property(s => s.LastSeenUtc).CurrentValue = DateTimeOffset.UtcNow.AddDays(-(ttlDays + 1));
            await db.SaveChangesAsync();
        }

        using (var scope = _fixture.Services.CreateScope())
        {
            var resolver = scope.ServiceProvider.GetRequiredService<IActiveProfileContextResolver>();
            var resolved = await resolver.ResolveAsync(TestAuthHandler.TestUserId, token);
            resolved.ShouldBeNull();
        }

        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var session = await db.DeviceSessions.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == sessionId);

            session.RevokedOnUtc.ShouldNotBeNull();
            session.ActiveProfileId.ShouldBeNull();
            session.ParentVerifiedUntilUtc.ShouldBeNull();
        }
    }
}
