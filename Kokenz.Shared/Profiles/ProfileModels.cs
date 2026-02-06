using System;
using System.Collections.Generic;

namespace Kokenz.Shared.Profiles;

public enum ProfileType
{
    Parent = 0,
    Child = 1
}

public enum SyncStatus
{
    Synced = 0,
    Pending = 1,
    Failed = 2,
    Conflict = 3
}

public sealed record ProfileSummary(
    Guid Id,
    string Name,
    ProfileType Type,
    bool IsActive,
    bool RequiresPin,
    bool IsPinLocked,
    SyncStatus SyncStatus,
    DateTimeOffset LastModifiedOn);

public sealed record ProfileListResult(
    IReadOnlyList<ProfileSummary> Profiles,
    Guid? ActiveProfileId,
    bool IsFromCache);

public sealed record CreateProfileRequest(string Name, ProfileType Type);

public sealed record CreateProfileResult(
    Guid ProfileId,
    bool Created,
    bool IsPending,
    string? Error)
{
    public bool Success => string.IsNullOrWhiteSpace(Error);
}

public static class ProfileTypeExtensions
{
    public static ProfileType FromApi(string value)
    {
        if (string.Equals(value, "parent", StringComparison.OrdinalIgnoreCase))
        {
            return ProfileType.Parent;
        }

        if (string.Equals(value, "child", StringComparison.OrdinalIgnoreCase))
        {
            return ProfileType.Child;
        }

        throw new ArgumentOutOfRangeException(nameof(value), $"Unknown profile type '{value}'.");
    }

    public static string ToApiString(this ProfileType type) => type switch
    {
        ProfileType.Parent => "parent",
        ProfileType.Child => "child",
        _ => "child"
    };
}
