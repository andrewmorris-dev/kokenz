using Kokenz.Shared.Profiles;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Profiles;

namespace Kokenz.Web.Modules.Auth.Services;

public sealed class ServerProfileService(HandlerInvoker handler) : IProfileService
{
    public event Action? ProfilesChanged
    {
        add { }
        remove { }
    }

    public async Task<ProfileListResult> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default)
    {
        var response = await handler.Execute<GetProfiles.Response>(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var profiles = response.Profiles
            .Select(profile => new ProfileSummary(
                profile.Id,
                profile.Name,
                ProfileTypeExtensions.FromApi(profile.Type),
                profile.IsActive,
                profile.RequiresPin,
                profile.IsPinLocked,
                SyncStatus.Synced,
                now))
            .ToList();

        return new ProfileListResult(profiles, response.ActiveProfileId, false);
    }

    public async Task<CreateProfileResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Type == ProfileType.Parent)
        {
            var response = await handler.Execute<CreateParentProfile.Request, CreateParentProfile.Response>(
                new CreateParentProfile.Request(request.Name),
                cancellationToken);
            return new CreateProfileResult(response.ProfileId, response.Created, false, null);
        }

        var child = await handler.Execute<CreateChildProfile.Request, CreateChildProfile.Response>(
            new CreateChildProfile.Request(request.Name),
            cancellationToken);
        return new CreateProfileResult(child.ProfileId, true, false, null);
    }
}
