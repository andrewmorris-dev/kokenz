using System;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Results;

namespace Kokenz.Shared.Profiles;

/// <summary>
/// UI-facing profiles application service.
/// <para/>
/// In client-side render modes (WASM/MAUI), this service is backed by an offline-first handler pipeline
/// (local store + optional gateway calls). In Interactive Server, it is backed by in-process server handlers.
/// </summary>
public interface IProfileService
{
    event Action? ProfilesChanged;

    Task<Result<ProfileListResult>> GetProfilesAsync(bool forceRefresh = false, CancellationToken cancellationToken = default);
    Task<Result<CreateProfileResult>> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default);
}
