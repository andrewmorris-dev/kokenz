using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.App.Profiles.Gateway;
using Kokenz.Shared.App.Profiles.Handlers;
using Kokenz.Shared.App.Profiles.Stores;
using Kokenz.Shared.App.Profiles.Sync;
using Microsoft.Extensions.Logging.Abstractions;

namespace Kokenz.Test.Unit.Shared.Profiles;

public sealed class GetProfilesHandlerTests
{
    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task HandleAsync_WhenRemoteHasNoActiveProfileAndLocalActiveNotInRemote_ClearsActiveProfileId()
    {
        var now = DateTimeOffset.UtcNow;

        var oldProfileId = Guid.NewGuid();
        var localStore = new FakeProfileStore(
            profiles:
            [
                new ProfileSummary(
                    oldProfileId,
                    "Old profile",
                    ProfileType.Parent,
                    IsActive: true,
                    RequiresPin: false,
                    IsPinLocked: false,
                    SyncStatus.Synced,
                    now)
            ],
            activeProfileId: oldProfileId);

        var newProfileId = Guid.NewGuid();
        var api = new FakeProfilesGatewayClient(
            new ProfilesGatewayListResult(
                Profiles:
                [
                    new ProfileSummary(
                        newProfileId,
                        "New profile",
                        ProfileType.Parent,
                        IsActive: true,
                        RequiresPin: false,
                        IsPinLocked: false,
                        SyncStatus.Synced,
                        now)
                ],
                ActiveProfileId: null));

        var sync = new FakeProfileSyncOrchestrator();
        var handler = new GetProfilesHandler(localStore, api, sync, NullLogger<GetProfilesHandler>.Instance);

        var result = await handler.HandleAsync(new GetProfilesQuery(ForceRefresh: true), CancellationToken.None);

        result.Profiles.Select(profile => profile.Id).ShouldBe([newProfileId]);
        result.ActiveProfileId.ShouldBeNull();
        localStore.ActiveProfileId.ShouldBeNull();
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public async Task HandleAsync_WhenLocalActiveProfileIdMissingFromLocalProfiles_ClearsActiveProfileId()
    {
        var now = DateTimeOffset.UtcNow;

        var localProfileId = Guid.NewGuid();
        var staleActiveProfileId = Guid.NewGuid();
        var localStore = new FakeProfileStore(
            profiles:
            [
                new ProfileSummary(
                    localProfileId,
                    "Only profile",
                    ProfileType.Parent,
                    IsActive: true,
                    RequiresPin: false,
                    IsPinLocked: false,
                    SyncStatus.Synced,
                    now)
            ],
            activeProfileId: staleActiveProfileId);

        var api = new ThrowingProfilesGatewayClient();
        var sync = new FakeProfileSyncOrchestrator();
        var handler = new GetProfilesHandler(localStore, api, sync, NullLogger<GetProfilesHandler>.Instance);

        var result = await handler.HandleAsync(new GetProfilesQuery(ForceRefresh: false), CancellationToken.None);

        result.ActiveProfileId.ShouldBeNull();
        localStore.ActiveProfileId.ShouldBeNull();
    }

    private sealed class FakeProfileStore(
        IReadOnlyList<ProfileSummary> profiles,
        Guid? activeProfileId) : IProfileStore
    {
        private readonly List<ProfileSummary> _profiles = [.. profiles];

        public event Action? ProfilesChanged;

        public Guid? ActiveProfileId { get; private set; } = activeProfileId;

        public Task<IReadOnlyList<ProfileSummary>> GetProfilesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ProfileSummary>>([.. _profiles]);

        public Task UpsertProfilesAsync(IEnumerable<ProfileSummary> profiles, CancellationToken cancellationToken = default)
        {
            foreach (var profile in profiles)
            {
                Upsert(profile);
            }

            ProfilesChanged?.Invoke();
            return Task.CompletedTask;
        }

        public Task UpsertProfileAsync(ProfileSummary profile, CancellationToken cancellationToken = default)
        {
            Upsert(profile);
            ProfilesChanged?.Invoke();
            return Task.CompletedTask;
        }

        public Task RemoveProfileAsync(Guid profileId, CancellationToken cancellationToken = default)
        {
            _profiles.RemoveAll(profile => profile.Id == profileId);
            ProfilesChanged?.Invoke();
            return Task.CompletedTask;
        }

        public Task<Guid?> GetActiveProfileIdAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(ActiveProfileId);

        public Task SetActiveProfileAsync(Guid? profileId, DateTimeOffset selectedOn, CancellationToken cancellationToken = default)
        {
            ActiveProfileId = profileId;
            ProfilesChanged?.Invoke();
            return Task.CompletedTask;
        }

        private void Upsert(ProfileSummary profile)
        {
            var index = _profiles.FindIndex(candidate => candidate.Id == profile.Id);
            if (index >= 0)
            {
                _profiles[index] = profile;
            }
            else
            {
                _profiles.Add(profile);
            }
        }
    }

    private sealed class FakeProfilesGatewayClient(ProfilesGatewayListResult listResult) : IProfilesGatewayClient
    {
        public Task<ProfilesGatewayListResult> GetProfilesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(listResult);

        public Task<ProfilesGatewayCreateResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class ThrowingProfilesGatewayClient : IProfilesGatewayClient
    {
        public Task<ProfilesGatewayListResult> GetProfilesAsync(CancellationToken cancellationToken = default)
            => throw new HttpRequestException("boom");

        public Task<ProfilesGatewayCreateResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }

    private sealed class FakeProfileSyncOrchestrator : IProfileSyncOrchestrator
    {
        public Task<bool> TriggerSyncAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);
    }
}

