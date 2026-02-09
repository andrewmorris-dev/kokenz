namespace Kokenz.Shared.App.Profiles.Gateway;

/// <summary>
/// Internal transport client used by the offline-first handler pipeline to call gateway profile endpoints.
/// UI should use <see cref="IProfileService"/> and <see cref="IProfileSessionService"/> instead.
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
