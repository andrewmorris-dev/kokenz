using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.App.Profiles;
using Kokenz.Shared.App.Profiles.Stores;
using Kokenz.Shared.Offline;
using Microsoft.JSInterop;

namespace Kokenz.Web.Client.Stores;

public sealed class IndexedDbOfflineStore : IProfileStore, IOfflineCommandStore, IAsyncDisposable
{
    private readonly Lazy<Task<IJSObjectReference>> _moduleTask;

    public IndexedDbOfflineStore(IJSRuntime jsRuntime)
    {
        _moduleTask = new Lazy<Task<IJSObjectReference>>(
            () => jsRuntime.InvokeAsync<IJSObjectReference>("import", "/js/offline-store.js").AsTask());
    }

    public event Action? ProfilesChanged;

    public async Task<IReadOnlyList<ProfileSummary>> GetProfilesAsync(CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        var profiles = await module.InvokeAsync<ProfileSummary[]>("getProfiles", cancellationToken);
        return profiles;
    }

    public async Task UpsertProfilesAsync(IEnumerable<ProfileSummary> profiles, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        await module.InvokeVoidAsync("upsertProfiles", cancellationToken, profiles);
        ProfilesChanged?.Invoke();
    }

    public async Task UpsertProfileAsync(ProfileSummary profile, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        await module.InvokeVoidAsync("upsertProfile", cancellationToken, profile);
        ProfilesChanged?.Invoke();
    }

    public async Task RemoveProfileAsync(Guid profileId, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        await module.InvokeVoidAsync("removeProfile", cancellationToken, profileId);
        ProfilesChanged?.Invoke();
    }

    public async Task<Guid?> GetActiveProfileIdAsync(CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        return await module.InvokeAsync<Guid?>("getActiveProfileId", cancellationToken);
    }

    public async Task SetActiveProfileAsync(Guid? profileId, DateTimeOffset selectedOn, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        await module.InvokeVoidAsync("setActiveProfile", cancellationToken, profileId, selectedOn);
        ProfilesChanged?.Invoke();
    }

    public async Task EnqueueAsync(OfflineCommand command, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        await module.InvokeVoidAsync("addCommand", cancellationToken, command);
    }

    public async Task<IReadOnlyList<OfflineCommand>> GetPendingAsync(int maxBatch, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        var commands = await module.InvokeAsync<OfflineCommand[]>("getPendingCommands", cancellationToken, maxBatch);
        return commands;
    }

    public async Task UpdateAsync(OfflineCommand command, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        await module.InvokeVoidAsync("updateCommand", cancellationToken, command);
    }

    public async Task RemoveAsync(Guid commandId, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleAsync();
        await module.InvokeVoidAsync("removeCommand", cancellationToken, commandId);
    }

    public async ValueTask DisposeAsync()
    {
        if (_moduleTask.IsValueCreated)
        {
            var module = await _moduleTask.Value;
            await module.DisposeAsync();
        }
    }

    private Task<IJSObjectReference> GetModuleAsync() => _moduleTask.Value;
}
