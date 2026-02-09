using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Kokenz.Shared.Profiles.Gateway;

/// <summary>
/// Internal transport client used by the offline-first handler pipeline to call gateway profile endpoints.
/// UI should use <see cref="Kokenz.Shared.Profiles.IProfileService"/> and <see cref="Kokenz.Shared.Profiles.IProfileSessionService"/> instead.
/// </summary>
internal interface IProfilesGatewayClient
{
    Task<ProfilesGatewayListResult> GetProfilesAsync(CancellationToken cancellationToken = default);
    Task<ProfilesGatewayCreateResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default);
}

internal sealed record ProfilesGatewayListResult(
    IReadOnlyList<ProfileSummary> Profiles,
    Guid? ActiveProfileId);

internal sealed record ProfilesGatewayCreateResult(Guid ProfileId, bool Created);
