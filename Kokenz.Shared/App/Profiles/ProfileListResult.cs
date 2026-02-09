namespace Kokenz.Shared.App.Profiles;

public sealed record ProfileListResult(
    IReadOnlyList<ProfileSummary> Profiles,
    Guid? ActiveProfileId,
    bool IsFromCache);

