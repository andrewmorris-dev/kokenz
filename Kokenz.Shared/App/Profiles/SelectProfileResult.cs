namespace Kokenz.Shared.App.Profiles;

public sealed record SelectProfileResult(
    Guid ProfileId,
    ProfileType ProfileType,
    string DeviceSessionToken,
    DateTimeOffset? ParentVerifiedUntilUtc);

