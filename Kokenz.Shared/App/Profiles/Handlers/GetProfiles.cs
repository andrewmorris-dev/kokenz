using Kokenz.Shared.App.Profiles.Gateway;
using Kokenz.Shared.App.Profiles.Stores;
using Kokenz.Shared.App.Profiles.Sync;
using Kokenz.Shared.Offline.Handlers;
using Microsoft.Extensions.Logging;

namespace Kokenz.Shared.App.Profiles.Handlers;

internal sealed class GetProfilesHandler : IClientHandler<GetProfilesQuery, ProfileListResult>
{
    private readonly IProfileStore _store;
    private readonly IProfilesGatewayClient _api;
    private readonly IProfileSyncOrchestrator _sync;
    private readonly ILogger<GetProfilesHandler> _logger;
    private int _backgroundRefreshInProgress;

    // Keep the constructor public so DI can instantiate this internal type.
    public GetProfilesHandler(
        IProfileStore store,
        IProfilesGatewayClient api,
        IProfileSyncOrchestrator sync,
        ILogger<GetProfilesHandler> logger)
    {
        _store = store;
        _api = api;
        _sync = sync;
        _logger = logger;
    }

    public async Task<ProfileListResult> HandleAsync(GetProfilesQuery request, CancellationToken cancellationToken)
    {
        var localProfiles = await _store.GetProfilesAsync(cancellationToken);
        var activeProfileId = await _store.GetActiveProfileIdAsync(cancellationToken);

        // The active profile selection is persisted in a local store (IndexedDB on web). That store is not user-scoped
        // today, so it can contain stale selections after logout/sign-in or between test accounts. Always validate that
        // the selection exists in the current profile list before trusting it.
        if (activeProfileId.HasValue && localProfiles.All(profile => profile.Id != activeProfileId.Value))
        {
            activeProfileId = null;

            try
            {
                await _store.SetActiveProfileAsync(null, DateTimeOffset.UtcNow, cancellationToken);
            }
            catch
            {
                // Ignore cleanup failures - the selection will be corrected on the next successful refresh.
            }
        }

        if (!request.ForceRefresh && localProfiles.Count > 0)
        {
            TryStartBackgroundRefresh();
            _ = _sync.TriggerSyncAsync(CancellationToken.None);
            return new ProfileListResult(localProfiles, activeProfileId, true);
        }

        try
        {
            var remote = await _api.GetProfilesAsync(cancellationToken);
            var merged = MergeProfiles(localProfiles, remote.Profiles);

            var resolvedActive = ResolveActiveProfileId(merged, remote.ActiveProfileId, activeProfileId);
            await ApplySnapshotAsync(localProfiles, merged, activeProfileId, resolvedActive, cancellationToken);

            _ = _sync.TriggerSyncAsync(CancellationToken.None);
            return new ProfileListResult(merged, resolvedActive, false);
        }
        catch (HttpRequestException)
        {
            return new ProfileListResult(localProfiles, activeProfileId, true);
        }
        catch (ProfilesGatewayClientException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Profile list failed with status {StatusCode}.", ex.StatusCode);
            }

            return new ProfileListResult(localProfiles, activeProfileId, true);
        }
    }

    private void TryStartBackgroundRefresh()
    {
        if (System.Threading.Interlocked.Exchange(ref _backgroundRefreshInProgress, 1) == 1)
        {
            return;
        }

        _ = RefreshFromServerAsync()
            .ContinueWith(
                _ => System.Threading.Interlocked.Exchange(ref _backgroundRefreshInProgress, 0),
                TaskScheduler.Default);
    }

    private async Task RefreshFromServerAsync()
    {
        try
        {
            var localProfiles = await _store.GetProfilesAsync(CancellationToken.None);
            var activeProfileId = await _store.GetActiveProfileIdAsync(CancellationToken.None);
            var remote = await _api.GetProfilesAsync(CancellationToken.None);
            var merged = MergeProfiles(localProfiles, remote.Profiles);

            var resolvedActive = remote.ActiveProfileId ?? activeProfileId;
            await ApplySnapshotAsync(localProfiles, merged, activeProfileId, resolvedActive, CancellationToken.None);
        }
        catch
        {
            // Ignore background refresh failures.
        }
    }

    private async Task ApplySnapshotAsync(
        IReadOnlyList<ProfileSummary> localProfiles,
        IReadOnlyList<ProfileSummary> mergedProfiles,
        Guid? currentActiveProfileId,
        Guid? resolvedActiveProfileId,
        CancellationToken cancellationToken)
    {
        await RemoveMissingProfilesAsync(localProfiles, mergedProfiles, cancellationToken);

        var profilesToUpsert = GetProfilesToUpsert(localProfiles, mergedProfiles);
        if (profilesToUpsert.Count > 0)
        {
            await _store.UpsertProfilesAsync(profilesToUpsert, cancellationToken);
        }

        if (resolvedActiveProfileId != currentActiveProfileId)
        {
            await _store.SetActiveProfileAsync(resolvedActiveProfileId, DateTimeOffset.UtcNow, cancellationToken);
        }
    }

    private async Task RemoveMissingProfilesAsync(
        IReadOnlyList<ProfileSummary> localProfiles,
        IReadOnlyList<ProfileSummary> mergedProfiles,
        CancellationToken cancellationToken)
    {
        var mergedIds = mergedProfiles.Select(profile => profile.Id).ToHashSet();
        foreach (var profile in localProfiles.Where(profile => !mergedIds.Contains(profile.Id)))
        {
            await _store.RemoveProfileAsync(profile.Id, cancellationToken);
        }
    }

    private static IReadOnlyList<ProfileSummary> GetProfilesToUpsert(
        IReadOnlyList<ProfileSummary> localProfiles,
        IReadOnlyList<ProfileSummary> mergedProfiles)
    {
        if (mergedProfiles.Count == 0)
        {
            return Array.Empty<ProfileSummary>();
        }

        var localById = localProfiles.ToDictionary(profile => profile.Id);
        var changed = new List<ProfileSummary>();
        foreach (var merged in mergedProfiles)
        {
            if (!localById.TryGetValue(merged.Id, out var existing) || existing != merged)
            {
                changed.Add(merged);
            }
        }

        return changed;
    }

    private static bool IsSameServerSnapshot(ProfileSummary local, ProfileSummary remote)
    {
        return local.Id == remote.Id
               && local.Name == remote.Name
               && local.Type == remote.Type
               && local.IsActive == remote.IsActive
               && local.RequiresPin == remote.RequiresPin
               && local.IsPinLocked == remote.IsPinLocked;
    }

    private static IReadOnlyList<ProfileSummary> MergeProfiles(
        IReadOnlyList<ProfileSummary> local,
        IReadOnlyList<ProfileSummary> remote)
    {
        var merged = new Dictionary<Guid, ProfileSummary>();
        var localById = local.ToDictionary(profile => profile.Id);
        foreach (var profile in remote)
        {
            var syncedRemote = profile with { SyncStatus = SyncStatus.Synced };

            // The gateway does not supply timestamps, so avoid mutating LastModifiedOn on every fetch.
            // If the server snapshot is unchanged, keep the locally stored record as-is.
            if (localById.TryGetValue(profile.Id, out var localProfile)
                && localProfile.SyncStatus == SyncStatus.Synced
                && IsSameServerSnapshot(localProfile, syncedRemote))
            {
                merged[profile.Id] = localProfile;
            }
            else
            {
                merged[profile.Id] = syncedRemote;
            }
        }

        foreach (var profile in local)
        {
            if (profile.SyncStatus == SyncStatus.Synced)
            {
                continue;
            }

            if (!merged.ContainsKey(profile.Id))
            {
                merged[profile.Id] = profile;
            }
        }

            return merged.Values
            .OrderBy(profile => profile.Type)
            .ThenBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Guid? ResolveActiveProfileId(
        IReadOnlyList<ProfileSummary> mergedProfiles,
        Guid? remoteActiveProfileId,
        Guid? localActiveProfileId)
    {
        if (remoteActiveProfileId is { } remote
            && mergedProfiles.Any(profile => profile.Id == remote))
        {
            return remote;
        }

        if (localActiveProfileId is { } local
            && mergedProfiles.Any(profile => profile.Id == local))
        {
            return local;
        }

        return null;
    }
}
