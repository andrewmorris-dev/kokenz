using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Offline;
using Kokenz.Shared.Profiles.Gateway;
using Microsoft.Extensions.Logging;

namespace Kokenz.Shared.Profiles.Sync;

internal sealed class ProfileSyncOrchestrator : IProfileSyncOrchestrator
{
    private readonly IOfflineCommandStore _commandStore;
    private readonly IProfileStore _profileStore;
    private readonly IProfilesGatewayClient _api;
    private readonly ILogger<ProfileSyncOrchestrator> _logger;

    // Keep the constructor public so DI can instantiate this internal type.
    public ProfileSyncOrchestrator(
        IOfflineCommandStore commandStore,
        IProfileStore profileStore,
        IProfilesGatewayClient api,
        ILogger<ProfileSyncOrchestrator> logger)
    {
        _commandStore = commandStore;
        _profileStore = profileStore;
        _api = api;
        _logger = logger;
    }

    private const int MaxBatchSize = 20;
    private static readonly SemaphoreSlim SyncLock = new(1, 1);

    public async Task<bool> TriggerSyncAsync(CancellationToken cancellationToken = default)
    {
        await SyncLock.WaitAsync(cancellationToken);
        try
        {
            var pending = await _commandStore.GetPendingAsync(MaxBatchSize, cancellationToken);
            if (pending.Count == 0)
            {
                return false;
            }

            foreach (var command in pending)
            {
                if (command.Type != ProfileCommandTypes.CreateProfile)
                {
                    continue;
                }

                var payload = JsonSerializer.Deserialize<CreateProfilePayload>(command.Payload);
                if (payload is null)
                {
                    await _commandStore.RemoveAsync(command.Id, cancellationToken);
                    continue;
                }

                try
                {
                    var result = await _api.CreateProfileAsync(
                        new CreateProfileRequest(payload.Name, payload.Type),
                        cancellationToken);

                    await _commandStore.RemoveAsync(command.Id, cancellationToken);
                    await ReplaceLocalProfileAsync(payload.LocalProfileId, result.ProfileId, payload, cancellationToken);
                }
                catch (HttpRequestException)
                {
                    return false;
                }
                catch (ProfilesGatewayClientException ex)
                {
                    if (_logger.IsEnabled(LogLevel.Warning))
                    {
                        _logger.LogWarning(ex, "Profile sync failed with status {StatusCode}.", ex.StatusCode);
                    }

                    await MarkProfileFailedAsync(payload, cancellationToken);
                    var failed = command with
                    {
                        Status = OfflineCommandStatus.Failed,
                        AttemptCount = command.AttemptCount + 1,
                        LastAttemptOn = DateTimeOffset.UtcNow,
                        LastError = ex.Message
                    };
                    await _commandStore.UpdateAsync(failed, cancellationToken);
                }
            }

            return true;
        }
        finally
        {
            SyncLock.Release();
        }
    }

    private async Task ReplaceLocalProfileAsync(
        Guid localProfileId,
        Guid serverProfileId,
        CreateProfilePayload payload,
        CancellationToken cancellationToken)
    {
        if (localProfileId != Guid.Empty && localProfileId != serverProfileId)
        {
            await _profileStore.RemoveProfileAsync(localProfileId, cancellationToken);
        }

        var now = DateTimeOffset.UtcNow;
        var profile = new ProfileSummary(
            serverProfileId,
            payload.Name,
            payload.Type,
            true,
            payload.Type == ProfileType.Parent,
            false,
            SyncStatus.Synced,
            now);

        await _profileStore.UpsertProfileAsync(profile, cancellationToken);

        var active = await _profileStore.GetActiveProfileIdAsync(cancellationToken);
        if (active == localProfileId)
        {
            await _profileStore.SetActiveProfileAsync(serverProfileId, now, cancellationToken);
        }
    }

    private async Task MarkProfileFailedAsync(CreateProfilePayload payload, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var profile = new ProfileSummary(
            payload.LocalProfileId,
            payload.Name,
            payload.Type,
            true,
            payload.Type == ProfileType.Parent,
            false,
            SyncStatus.Failed,
            now);

        await _profileStore.UpsertProfileAsync(profile, cancellationToken);
    }

    public sealed record CreateProfilePayload(Guid LocalProfileId, string Name, ProfileType Type);
}
