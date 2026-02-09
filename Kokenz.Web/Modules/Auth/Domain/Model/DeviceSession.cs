using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Model;

/// <summary>
/// Represents a device session used to track active profile selection and parent verification state.
/// </summary>
/// <remarks>
/// Clients present a device session token; the system stores only a hash (<see cref="TokenHash"/>) to avoid
/// persisting raw tokens. The session can be revoked and can cache which profile is currently selected.
/// </remarks>
public sealed class DeviceSession : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;

    public Guid? ActiveProfileId { get; private set; }
    public DateTimeOffset? ParentVerifiedUntilUtc { get; private set; }

    public DateTimeOffset LastSeenUtc { get; private set; }
    public DateTimeOffset? RevokedOnUtc { get; private set; }

    /// <summary>
    /// Creates a new device session for a user.
    /// </summary>
    public static DeviceSession Create(Guid userId, string tokenHash, DateTimeOffset now)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException("Device session token hash is required.", nameof(tokenHash));
        }

        return new DeviceSession
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TokenHash = tokenHash,
            LastSeenUtc = now
        };
    }

    /// <summary>
    /// Selects an active profile for this session and optionally records a parent verification window.
    /// </summary>
    public void SelectProfile(Guid profileId, DateTimeOffset now, DateTimeOffset? parentVerifiedUntilUtc)
    {
        if (profileId == Guid.Empty)
        {
            throw new ArgumentException("Profile id is required.", nameof(profileId));
        }

        ActiveProfileId = profileId;
        ParentVerifiedUntilUtc = parentVerifiedUntilUtc;
        LastSeenUtc = now;
    }

    /// <summary>
    /// Clears any active profile selection and parent verification state.
    /// </summary>
    public void ClearSelection(DateTimeOffset now)
    {
        ActiveProfileId = null;
        ParentVerifiedUntilUtc = null;
        LastSeenUtc = now;
    }

    /// <summary>
    /// Clears parent verification state while keeping the active profile selection.
    /// </summary>
    public void ClearParentVerification(DateTimeOffset now)
    {
        ParentVerifiedUntilUtc = null;
        LastSeenUtc = now;
    }

    /// <summary>
    /// Updates last-seen timestamp.
    /// </summary>
    public void Touch(DateTimeOffset now)
    {
        LastSeenUtc = now;
    }

    /// <summary>
    /// Marks the session as revoked.
    /// </summary>
    public void Revoke(DateTimeOffset now)
    {
        RevokedOnUtc = now;
        LastSeenUtc = now;
    }
}
