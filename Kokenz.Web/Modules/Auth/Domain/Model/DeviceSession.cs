using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Model;

public sealed class DeviceSession : Entity<Guid>
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;

    public Guid? ActiveProfileId { get; private set; }
    public DateTimeOffset? ParentVerifiedUntilUtc { get; private set; }

    public DateTimeOffset LastSeenUtc { get; private set; }
    public DateTimeOffset? RevokedOnUtc { get; private set; }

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

    public void ClearSelection(DateTimeOffset now)
    {
        ActiveProfileId = null;
        ParentVerifiedUntilUtc = null;
        LastSeenUtc = now;
    }

    public void ClearParentVerification(DateTimeOffset now)
    {
        ParentVerifiedUntilUtc = null;
        LastSeenUtc = now;
    }

    public void Touch(DateTimeOffset now)
    {
        LastSeenUtc = now;
    }

    public void Revoke(DateTimeOffset now)
    {
        RevokedOnUtc = now;
        LastSeenUtc = now;
    }
}
