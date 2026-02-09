using System;

namespace Kokenz.Shared.Profiles;

public sealed record SelectProfileResult(
    Guid ProfileId,
    ProfileType ProfileType,
    string DeviceSessionToken,
    DateTimeOffset? ParentVerifiedUntilUtc);

public sealed record LockProfileResult;

public sealed record ParentPinResetRequestedResult;

public sealed record ParentPinResetConfirmedResult(Guid ProfileId);

