using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Options;
using Kokenz.Web.Modules.Auth.Policies;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Shared.Auth.Profiles;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SharedChildProfileCreated = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileCreated;
using SharedChildProfileDisabled = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileDisabled;
using SharedChildProfileEnabled = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileEnabled;
using SharedParentPinChanged = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinChanged;
using SharedParentPinResetCompleted = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinResetCompleted;
using SharedParentPinResetRequested = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinResetRequested;
using SharedParentPinSet = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinSet;
using SharedParentProfileCreated = Kokenz.Web.Shared.Auth.Profiles.Events.ParentProfileCreated;

namespace Kokenz.Test.Integration.Modules.Auth;

[Collection("Seeder")]
public sealed class ProfileCommandTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly TestFixture _fixture;

    public ProfileCommandTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GetProfilesDoesNotCreateParentProfile()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();

        var response = await client.GetAsync("/api/auth/profiles");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var payload = await response.Content.ReadFromJsonAsync<GetProfiles.Response>();
        payload.ShouldNotBeNull();
        payload!.Profiles.ShouldBeEmpty();

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var profiles = await db.Profiles.IgnoreQueryFilters()
            .Where(profile => profile.UserId == TestAuthHandler.TestUserId && profile.DeletedOn == null)
            .ToListAsync();

        profiles.ShouldBeEmpty();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreateParentProfileCreatesProfileAndEmitsEvent()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;
        long? outboxMessageId = null;

        try
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/profiles/parent",
                new CreateParentProfile.Request("Parent"));

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var payload = await response.Content.ReadFromJsonAsync<CreateParentProfile.Response>();
            payload.ShouldNotBeNull();
            payload!.Created.ShouldBeTrue();
            profileId = payload.ProfileId;

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var profile = await db.Profiles.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == profileId);
            profile.Type.ShouldBe(ProfileType.Parent);

            var outbox = await FindOutboxEventAsync<SharedParentProfileCreated>(
                db,
                evt => evt.ProfileId == profileId);

            outbox.Event.ShouldNotBeNull();
            outbox.Event!.UserId.ShouldBe(TestAuthHandler.TestUserId);
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(profileId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreateChildProfileCreatesProfileAndEmitsEvent()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;
        long? outboxMessageId = null;

        try
        {
            var response = await client.PostAsJsonAsync(
                "/api/auth/profiles/children",
                new CreateChildProfile.Request("Kid"));

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var payload = await response.Content.ReadFromJsonAsync<CreateChildProfile.Response>();
            payload.ShouldNotBeNull();
            profileId = payload!.ProfileId;

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var profile = await db.Profiles.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == profileId);
            profile.Type.ShouldBe(ProfileType.Child);

            var outbox = await FindOutboxEventAsync<SharedChildProfileCreated>(
                db,
                evt => evt.ProfileId == profileId);

            outbox.Event.ShouldNotBeNull();
            outbox.Event!.DisplayName.ShouldBe("Kid");
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(profileId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task DisableAndEnableChildProfileEmitEvents()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            profileId = await CreateChildProfileAsync("Kid");

            var disableResponse = await client.PostAsync($"/api/auth/profiles/{profileId:D}/disable", null);
            disableResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var profile = await db.Profiles.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == profileId);
                profile.InactivatedOn.ShouldNotBeNull();

                var disabledEvent = await FindOutboxEventAsync<SharedChildProfileDisabled>(
                    db,
                    evt => evt.ProfileId == profileId);
                disabledEvent.Event.ShouldNotBeNull();
                if (disabledEvent.MessageId.HasValue)
                {
                    outboxMessageIds.Add(disabledEvent.MessageId.Value);
                }
            }

            var enableResponse = await client.PostAsync($"/api/auth/profiles/{profileId:D}/enable", null);
            enableResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var profile = await db.Profiles.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == profileId);
                profile.InactivatedOn.ShouldBeNull();

                var enabledEvent = await FindOutboxEventAsync<SharedChildProfileEnabled>(
                    db,
                    evt => evt.ProfileId == profileId);
                enabledEvent.Event.ShouldNotBeNull();
                if (enabledEvent.MessageId.HasValue)
                {
                    outboxMessageIds.Add(enabledEvent.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(profileId, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetParentPinEmitsSetAndChangedEvents()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            profileId = await CreateParentProfileAsync("Parent");

            var setResponse = await client.PostAsJsonAsync(
                "/api/auth/profiles/parent/pin",
                new SetParentPin.Request("1234", null));

            setResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var profile = await db.Profiles.AsNoTracking()
                    .SingleAsync(candidate => candidate.Id == profileId);
                profile.PinHash.ShouldNotBeNull();

                var pinSetEvent = await FindOutboxEventAsync<SharedParentPinSet>(
                    db,
                    evt => evt.ProfileId == profileId);
                pinSetEvent.Event.ShouldNotBeNull();
                if (pinSetEvent.MessageId.HasValue)
                {
                    outboxMessageIds.Add(pinSetEvent.MessageId.Value);
                }
            }

            var changeResponse = await client.PostAsJsonAsync(
                "/api/auth/profiles/parent/pin",
                new SetParentPin.Request("4321", "1234"));

            changeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var pinChangedEvent = await FindOutboxEventAsync<SharedParentPinChanged>(
                    db,
                    evt => evt.ProfileId == profileId);
                pinChangedEvent.Event.ShouldNotBeNull();
                if (pinChangedEvent.MessageId.HasValue)
                {
                    outboxMessageIds.Add(pinChangedEvent.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(profileId, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task RequestParentPinResetEmitsEvent()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            profileId = await CreateParentProfileAsync("Parent");

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var createdEvent = await FindOutboxEventAsync<SharedParentProfileCreated>(
                    db,
                    evt => evt.ProfileId == profileId);
                if (createdEvent.MessageId.HasValue)
                {
                    outboxMessageIds.Add(createdEvent.MessageId.Value);
                }
            }

            var requestId = Guid.NewGuid();
            client.DefaultRequestHeaders.Add("X-Request-Id", requestId.ToString());

            var response = await client.PostAsJsonAsync(
                "/api/auth/profiles/parent/pin/reset",
                new RequestParentPinReset.Request("parent@kokenz.local"));

            response.StatusCode.ShouldBe(HttpStatusCode.Accepted);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await FindOutboxEventAsync<SharedParentPinResetRequested>(
                    db,
                    evt => evt.RequestId == requestId);

                outbox.Event.ShouldNotBeNull();
                outbox.Event!.Email.ShouldBe("parent@kokenz.local");
                outbox.Event.ResetToken.ShouldNotBeNullOrWhiteSpace();
                outbox.Event.RequestId.ShouldBe(requestId);

                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(profileId, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ConfirmParentPinResetEmitsCompletionEvent()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            profileId = await CreateParentProfileAsync("Parent");

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var createdEvent = await FindOutboxEventAsync<SharedParentProfileCreated>(
                    db,
                    evt => evt.ProfileId == profileId);
                if (createdEvent.MessageId.HasValue)
                {
                    outboxMessageIds.Add(createdEvent.MessageId.Value);
                }
            }

            string token;
            using (var scope = _fixture.Services.CreateScope())
            {
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var user = await userManager.FindByIdAsync(TestAuthHandler.TestUserId.ToString());
                user.ShouldNotBeNull();

                token = await userManager.GenerateUserTokenAsync(
                    user!,
                    TokenOptions.DefaultProvider,
                    AuthTokenPurposes.ParentPinReset);
            }

            var requestId = Guid.NewGuid();
            client.DefaultRequestHeaders.Add("X-Request-Id", requestId.ToString());

            var response = await client.PostAsJsonAsync(
                "/api/auth/profiles/parent/pin/confirm",
                new ConfirmParentPinReset.Request("parent@kokenz.local", token, "1234"));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var pinSetEvent = await FindOutboxEventAsync<SharedParentPinSet>(
                    db,
                    evt => evt.ProfileId == profileId);
                if (pinSetEvent.MessageId.HasValue)
                {
                    outboxMessageIds.Add(pinSetEvent.MessageId.Value);
                }

                var outbox = await FindOutboxEventAsync<SharedParentPinResetCompleted>(
                    db,
                    evt => evt.RequestId == requestId);

                outbox.Event.ShouldNotBeNull();
                outbox.Event!.Email.ShouldBe("parent@kokenz.local");
                outbox.Event.ProfileId.ShouldBe(profileId.GetValueOrDefault());
                outbox.Event.UserId.ShouldBe(TestAuthHandler.TestUserId);
                outbox.Event.RequestId.ShouldBe(requestId);

                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(profileId, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetParentPinRequiresCurrentPinWhenAlreadySet()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;

        try
        {
            profileId = await CreateParentProfileAsync("Parent");

            var setResponse = await client.PostAsJsonAsync(
                "/api/auth/profiles/parent/pin",
                new SetParentPin.Request("1234", null));

            setResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var changeResponse = await client.PostAsJsonAsync(
                "/api/auth/profiles/parent/pin",
                new SetParentPin.Request("4321", null));

            changeResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(profileId, Array.Empty<long>());
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SelectProfileRequiresPinForParent()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;

        try
        {
            profileId = await CreateParentProfileAsync("Parent");
            await SetParentPinAsync(client, "1234");

            var missingPinResponse = await client.PostAsJsonAsync(
                "/api/auth/profiles/select",
                new SelectProfile.Request(profileId.Value, null));
            missingPinResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            var successResponse = await client.PostAsJsonAsync(
                "/api/auth/profiles/select",
                new SelectProfile.Request(profileId.Value, "1234"));
            successResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            await CleanupAsync(profileId, Array.Empty<long>());
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SelectProfileLocksOutAfterMaxFailures()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;

        try
        {
            profileId = await CreateParentProfileAsync("Parent");
            await SetParentPinAsync(client, "1234");

            var maxAttempts = GetMaxPinAttempts();
            for (var attempt = 1; attempt < maxAttempts; attempt++)
            {
                var response = await client.PostAsJsonAsync(
                    "/api/auth/profiles/select",
                    new SelectProfile.Request(profileId.Value, "0000"));
                response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            }

            var lockedOutResponse = await client.PostAsJsonAsync(
                "/api/auth/profiles/select",
                new SelectProfile.Request(profileId.Value, "0000"));
            lockedOutResponse.StatusCode.ShouldBe((HttpStatusCode)423);
        }
        finally
        {
            await CleanupAsync(profileId, Array.Empty<long>());
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SelectProfileTokenIncludesProfileClaims()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        Guid? profileId = null;

        try
        {
            profileId = await CreateParentProfileAsync("Parent");
            await SetParentPinAsync(client, "1234");

            var response = await client.PostAsJsonAsync(
                "/api/auth/profiles/select-token",
                new SelectProfileToken.Request(profileId.Value, "1234"));
            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            var payload = await response.Content.ReadFromJsonAsync<SelectProfileToken.Response>();
            payload.ShouldNotBeNull();
            payload!.ProfileId.ShouldBe(profileId.Value);
            payload.ProfileType.ShouldBe("parent");
            payload.TokenType.ShouldBe("Bearer");
            payload.ExpiresIn.ShouldBeGreaterThan(0);

            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(payload.AccessToken);

            token.Claims.ShouldContain(claim => claim.Type == "sub" && claim.Value == TestAuthHandler.TestUserId.ToString());
            token.Claims.ShouldContain(claim => claim.Type == AuthClaimTypes.ProfileId && claim.Value == profileId.Value.ToString("N"));
            token.Claims.ShouldContain(claim => claim.Type == AuthClaimTypes.ProfileType && claim.Value == "parent");
        }
        finally
        {
            await CleanupAsync(profileId, Array.Empty<long>());
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SelectProfileTokenRequiresScope()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Scope", "none");
        Guid? profileId = null;

        try
        {
            profileId = await CreateParentProfileAsync("Parent");
            await SetParentPinAsync(client, "1234");

            var response = await client.PostAsJsonAsync(
                "/api/auth/profiles/select-token",
                new SelectProfileToken.Request(profileId.Value, "1234"));
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            await CleanupAsync(profileId, Array.Empty<long>());
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SelectProfileTokenRequiresClientId()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-ClientId", "unknown-client");
        Guid? profileId = null;

        try
        {
            profileId = await CreateParentProfileAsync("Parent");
            await SetParentPinAsync(client, "1234");

            var response = await client.PostAsJsonAsync(
                "/api/auth/profiles/select-token",
                new SelectProfileToken.Request(profileId.Value, "1234"));
            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            await CleanupAsync(profileId, Array.Empty<long>());
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SelectProfileTokenAllowsCookieAuthWithoutScope()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Auth-Type", IdentityConstants.ApplicationScheme);
        client.DefaultRequestHeaders.Add("X-Test-Scope", "none");
        client.DefaultRequestHeaders.Add("X-Test-ClientId", "none");
        Guid? profileId = null;

        try
        {
            profileId = await CreateParentProfileAsync("Parent");
            await SetParentPinAsync(client, "1234");

            var response = await client.PostAsJsonAsync(
                "/api/auth/profiles/select-token",
                new SelectProfileToken.Request(profileId.Value, "1234"));
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            await CleanupAsync(profileId, Array.Empty<long>());
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SelectProfileTokenRequiresAuthentication()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Auth-Result", "none");

        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/select-token",
            new SelectProfileToken.Request(Guid.NewGuid(), "1234"));
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ParentOnlyEndpointIsForbiddenForChildProfile()
    {
        await EnsureTestUserAsync();
        await RemoveProfilesAsync();

        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-Profile-Type", "child");

        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/children",
            new CreateChildProfile.Request("Kid"));
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private async Task EnsureTestUserAsync()
    {
        using var scope = _fixture.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var user = await userManager.FindByIdAsync(TestAuthHandler.TestUserId.ToString());
        if (user is not null)
        {
            return;
        }

        user = new AppUser
        {
            Id = TestAuthHandler.TestUserId,
            UserName = "parent@kokenz.local",
            Email = "parent@kokenz.local",
            DisplayName = "Parent"
        };

        var result = await userManager.CreateAsync(user);
        result.Succeeded.ShouldBeTrue(result.Errors.FirstOrDefault()?.Description);
    }

    private async Task<Guid> CreateParentProfileAsync(string name)
    {
        var client = _fixture.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/parent",
            new CreateParentProfile.Request(name));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<CreateParentProfile.Response>();
        payload.ShouldNotBeNull();
        return payload!.ProfileId;
    }

    private async Task<Guid> CreateChildProfileAsync(string name)
    {
        var client = _fixture.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/children",
            new CreateChildProfile.Request(name));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<CreateChildProfile.Response>();
        payload.ShouldNotBeNull();
        return payload!.ProfileId;
    }

    private async Task RemoveProfilesAsync()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var profiles = await db.Profiles.IgnoreQueryFilters()
            .Where(profile => profile.UserId == TestAuthHandler.TestUserId)
            .ToListAsync();

        if (profiles.Count == 0)
        {
            return;
        }

        db.Profiles.RemoveRange(profiles);
        await db.SaveChangesAsync();
    }

    private static async Task<(long? MessageId, TEvent? Event)> FindOutboxEventAsync<TEvent>(
        AppDb db,
        Func<TEvent, bool> predicate)
    {
        var eventType = OutboxEventName.Resolve(typeof(TEvent));
        var outboxMessages = await db.OutboxMessages.AsNoTracking()
            .Where(message => message.MessageType == eventType)
            .OrderByDescending(message => message.Id)
            .ToListAsync();

        foreach (var message in outboxMessages)
        {
            var parsed = JsonSerializer.Deserialize<TEvent>(message.PayloadJson, JsonOptions);
            if (parsed is not null && predicate(parsed))
            {
                return (message.Id, parsed);
            }
        }

        return (null, default);
    }

    private async Task CleanupAsync(Guid? profileId, long? outboxMessageId)
    {
        var outboxMessageIds = outboxMessageId.HasValue
            ? new[] { outboxMessageId.Value }
            : Array.Empty<long>();

        await CleanupAsync(profileId, outboxMessageIds);
    }

    private async Task CleanupAsync(Guid? profileId, IReadOnlyCollection<long> outboxMessageIds)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        if (outboxMessageIds.Count > 0)
        {
            var messages = await db.OutboxMessages
                .Where(message => outboxMessageIds.Contains(message.Id))
                .ToListAsync();
            db.OutboxMessages.RemoveRange(messages);
        }

        if (profileId.HasValue)
        {
            var profile = await db.Profiles.IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == profileId.Value);
            if (profile is not null)
            {
                db.Profiles.Remove(profile);
            }
        }

        await db.SaveChangesAsync();
    }

    private int GetMaxPinAttempts()
    {
        using var scope = _fixture.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<AuthOptions>>().Value;
        return options.ParentPin.MaxFailedAttempts;
    }

    private static async Task SetParentPinAsync(HttpClient client, string newPin, string? currentPin = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/profiles/parent/pin",
            new SetParentPin.Request(newPin, currentPin));
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
