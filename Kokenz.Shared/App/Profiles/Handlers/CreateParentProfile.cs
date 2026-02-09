using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using Kokenz.Shared.Offline;
using Kokenz.Shared.Offline.Handlers;
using Kokenz.Shared.Profiles.Gateway;
using Kokenz.Shared.Profiles.Sync;
using Microsoft.Extensions.Logging;

namespace Kokenz.Shared.Profiles.Handlers;

public static class CreateParentProfile
{
    public sealed record Command(string Name);

    public sealed class Validator : AbstractValidator<Command>
    {
        private const int NameMaxLength = 80;

        public Validator()
        {
            RuleFor(command => command.Name)
                .NotEmpty()
                .Must(name => !string.IsNullOrWhiteSpace(name))
                .MaximumLength(NameMaxLength);
        }
    }
}

internal sealed class CreateParentProfileHandler : IClientHandler<CreateParentProfile.Command, CreateProfileResult>
{
    private readonly IProfileStore _store;
    private readonly IOfflineCommandStore _commandStore;
    private readonly IProfilesGatewayClient _api;
    private readonly IProfileSyncOrchestrator _sync;
    private readonly ILogger<CreateParentProfileHandler> _logger;

    // Keep the constructor public so DI can instantiate this internal type.
    public CreateParentProfileHandler(
        IProfileStore store,
        IOfflineCommandStore commandStore,
        IProfilesGatewayClient api,
        IProfileSyncOrchestrator sync,
        ILogger<CreateParentProfileHandler> logger)
    {
        _store = store;
        _commandStore = commandStore;
        _api = api;
        _sync = sync;
        _logger = logger;
    }

    public async Task<CreateProfileResult> HandleAsync(CreateParentProfile.Command request, CancellationToken cancellationToken)
        => await HandleAsync(request.Name, ProfileType.Parent, cancellationToken);

    private async Task<CreateProfileResult> HandleAsync(string name, ProfileType type, CancellationToken cancellationToken)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        var now = DateTimeOffset.UtcNow;
        var localId = Guid.CreateVersion7();
        var pendingProfile = new ProfileSummary(
            localId,
            trimmedName,
            type,
            true,
            type == ProfileType.Parent,
            false,
            SyncStatus.Pending,
            now);

        await _store.UpsertProfileAsync(pendingProfile, cancellationToken);

        try
        {
            var result = await _api.CreateProfileAsync(new CreateProfileRequest(trimmedName, type), cancellationToken);

            var syncedProfile = pendingProfile with
            {
                Id = result.ProfileId,
                SyncStatus = SyncStatus.Synced,
                LastModifiedOn = DateTimeOffset.UtcNow
            };

            if (result.ProfileId != localId)
            {
                await _store.RemoveProfileAsync(localId, cancellationToken);
            }

            await _store.UpsertProfileAsync(syncedProfile, cancellationToken);
            return new CreateProfileResult(result.ProfileId, result.Created, false, null);
        }
        catch (HttpRequestException)
        {
            var payload = new ProfileSyncOrchestrator.CreateProfilePayload(localId, trimmedName, type);
            var command = new OfflineCommand(
                Guid.CreateVersion7(),
                ProfileCommandTypes.CreateProfile,
                JsonSerializer.Serialize(payload),
                now,
                OfflineCommandStatus.Pending,
                0,
                null,
                null);

            await _commandStore.EnqueueAsync(command, cancellationToken);
            _ = _sync.TriggerSyncAsync(CancellationToken.None);

            return new CreateProfileResult(localId, true, true, null);
        }
        catch (ProfilesGatewayClientException ex)
        {
            if (_logger.IsEnabled(LogLevel.Warning))
            {
                _logger.LogWarning(ex, "Create profile failed with status {StatusCode}.", ex.StatusCode);
            }

            await _store.RemoveProfileAsync(localId, cancellationToken);
            return new CreateProfileResult(Guid.Empty, false, false, ex.Message);
        }
    }
}
