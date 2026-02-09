namespace Kokenz.Shared.App.Profiles;

public sealed record ProfileSummary(
    Guid Id,
    string Name,
    ProfileType Type,
    bool IsActive,
    bool RequiresPin,
    bool IsPinLocked,
    SyncStatus SyncStatus,
    DateTimeOffset LastModifiedOn);

