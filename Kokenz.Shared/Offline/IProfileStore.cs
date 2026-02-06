using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Profiles;

namespace Kokenz.Shared.Offline;

public interface IProfileStore
{
    event Action? ProfilesChanged;

    Task<IReadOnlyList<ProfileSummary>> GetProfilesAsync(CancellationToken cancellationToken = default);
    Task UpsertProfilesAsync(IEnumerable<ProfileSummary> profiles, CancellationToken cancellationToken = default);
    Task UpsertProfileAsync(ProfileSummary profile, CancellationToken cancellationToken = default);
    Task RemoveProfileAsync(Guid profileId, CancellationToken cancellationToken = default);

    Task<Guid?> GetActiveProfileIdAsync(CancellationToken cancellationToken = default);
    Task SetActiveProfileAsync(Guid? profileId, DateTimeOffset selectedOn, CancellationToken cancellationToken = default);
}
