using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Kokenz.Shared.Profiles.Api;

public interface IProfileApi
{
    Task<ProfileApiListResult> GetProfilesAsync(CancellationToken cancellationToken = default);
    Task<ProfileApiCreateResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default);
}

public sealed record ProfileApiListResult(
    IReadOnlyList<ProfileSummary> Profiles,
    Guid? ActiveProfileId);

public sealed record ProfileApiCreateResult(Guid ProfileId, bool Created);
