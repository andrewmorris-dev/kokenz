using System;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Offline;
using Kokenz.Shared.Offline.Handlers;
using Kokenz.Shared.Profiles.Handlers;

namespace Kokenz.Shared.Profiles;

internal sealed class ClientProfileService : IProfileService, IDisposable
{
    private readonly ClientHandlerInvoker _invoker;
    private readonly IProfileStore _store;

    public ClientProfileService(ClientHandlerInvoker invoker, IProfileStore store)
    {
        _invoker = invoker;
        _store = store;
        _store.ProfilesChanged += HandleProfilesChanged;
    }

    public event Action? ProfilesChanged;

    public Task<ProfileListResult> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
    {
        return _invoker.Execute<GetProfilesQuery, ProfileListResult>(new GetProfilesQuery(forceRefresh),
            cancellationToken);
    }

    public Task<CreateProfileResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
        => request.Type == ProfileType.Parent
            ? _invoker.Execute<CreateParentProfile.Command, CreateProfileResult>(
                new CreateParentProfile.Command(request.Name),
                cancellationToken)
            : _invoker.Execute<CreateChildProfile.Command, CreateProfileResult>(
                new CreateChildProfile.Command(request.Name),
                cancellationToken);

    public void Dispose()
    {
        _store.ProfilesChanged -= HandleProfilesChanged;
    }

    private void HandleProfilesChanged()
    {
        ProfilesChanged?.Invoke();
    }
}
