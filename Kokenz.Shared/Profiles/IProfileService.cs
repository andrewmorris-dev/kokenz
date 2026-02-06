using System;
using System.Threading;
using System.Threading.Tasks;

namespace Kokenz.Shared.Profiles;

public interface IProfileService
{
    event Action? ProfilesChanged;

    Task<ProfileListResult> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default);
    Task<CreateProfileResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default);
}
