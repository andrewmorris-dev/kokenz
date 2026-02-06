using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Offline;
using Kokenz.Shared.Offline.Handlers;
using Kokenz.Shared.Profiles.Api;
using Kokenz.Shared.Profiles.Sync;
using Microsoft.Extensions.Logging;

namespace Kokenz.Shared.Profiles.Handlers;

public sealed class GetProfilesHandler(
    IProfileStore store,
    IProfileApi api,
    IProfileSyncOrchestrator sync,
    ILogger<GetProfilesHandler> logger)
    : IClientHandler<GetProfilesQuery, ProfileListResult>
{
    public async Task<ProfileListResult> HandleAsync(GetProfilesQuery request, CancellationToken cancellationToken)
    {
        var localProfiles = await store.GetProfilesAsync(cancellationToken);
        var activeProfileId = await store.GetActiveProfileIdAsync(cancellationToken);

        if (!request.ForceRefresh && localProfiles.Count > 0)
        {
            _ = RefreshFromServerAsync(localProfiles, activeProfileId);
            _ = sync.TriggerSyncAsync(CancellationToken.None);
            return new ProfileListResult(localProfiles, activeProfileId, true);
        }

        try
        {
            var remote = await api.GetProfilesAsync(cancellationToken);
            var merged = MergeProfiles(localProfiles, remote.Profiles);
            await RemoveMissingProfilesAsync(localProfiles, merged, cancellationToken);
            await store.UpsertProfilesAsync(merged, cancellationToken);

            var resolvedActive = remote.ActiveProfileId ?? activeProfileId;
            if (resolvedActive.HasValue)
            {
                await store.SetActiveProfileAsync(resolvedActive, DateTimeOffset.UtcNow, cancellationToken);
            }

            _ = sync.TriggerSyncAsync(CancellationToken.None);
            return new ProfileListResult(merged, resolvedActive, false);
        }
        catch (HttpRequestException)
        {
            return new ProfileListResult(localProfiles, activeProfileId, true);
        }
        catch (ProfileApiException ex)
        {
            if (logger.IsEnabled(LogLevel.Warning))
            {
                logger.LogWarning(ex, "Profile list failed with status {StatusCode}.", ex.StatusCode);
            }

            return new ProfileListResult(localProfiles, activeProfileId, true);
        }
    }

    private async Task RefreshFromServerAsync(IReadOnlyList<ProfileSummary> localProfiles, Guid? activeProfileId)
    {
        try
        {
            var remote = await api.GetProfilesAsync(CancellationToken.None);
            var merged = MergeProfiles(localProfiles, remote.Profiles);
            await RemoveMissingProfilesAsync(localProfiles, merged, CancellationToken.None);
            await store.UpsertProfilesAsync(merged, CancellationToken.None);

            var resolvedActive = remote.ActiveProfileId ?? activeProfileId;
            if (resolvedActive.HasValue)
            {
                await store.SetActiveProfileAsync(resolvedActive, DateTimeOffset.UtcNow, CancellationToken.None);
            }
        }
        catch
        {
            // Ignore background refresh failures.
        }
    }

    private async Task RemoveMissingProfilesAsync(
        IReadOnlyList<ProfileSummary> localProfiles,
        IReadOnlyList<ProfileSummary> mergedProfiles,
        CancellationToken cancellationToken)
    {
        var mergedIds = mergedProfiles.Select(profile => profile.Id).ToHashSet();
        foreach (var profile in localProfiles)
        {
            if (!mergedIds.Contains(profile.Id))
            {
                await store.RemoveProfileAsync(profile.Id, cancellationToken);
            }
        }
    }

    private static IReadOnlyList<ProfileSummary> MergeProfiles(
        IReadOnlyList<ProfileSummary> local,
        IReadOnlyList<ProfileSummary> remote)
    {
        var merged = new Dictionary<Guid, ProfileSummary>();
        foreach (var profile in remote)
        {
            merged[profile.Id] = profile with { SyncStatus = SyncStatus.Synced };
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
}
