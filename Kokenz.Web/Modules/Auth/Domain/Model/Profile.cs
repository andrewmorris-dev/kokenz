using Kokenz.Web.Modules.Auth.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Model;

public class Profile : EntityWithAuditAndStatus<Guid>
{
    public Guid HouseholdId { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public ProfileType Type { get; private set; }

    public string? PinHash { get; private set; }
    public int PinFailedCount { get; private set; }
    public DateTimeOffset? PinLockoutEnd { get; private set; }
    public DateTimeOffset? PinLastChangedOn { get; private set; }

    public bool RequiresPin => Type == ProfileType.Parent;

    public static Profile CreateParent(Guid householdId, string displayName)
    {
        var profile = Create(householdId, displayName, ProfileType.Parent);
        profile.AddEvent(new ParentProfileCreated(profile.Id, profile.HouseholdId, profile.DisplayName));
        return profile;
    }

    public static Profile CreateChild(Guid householdId, string displayName)
    {
        var profile = Create(householdId, displayName, ProfileType.Child);
        profile.AddEvent(new ChildProfileCreated(profile.Id, profile.HouseholdId, profile.DisplayName));
        return profile;
    }

    public void Rename(string displayName)
    {
        DisplayName = NormalizeName(displayName);
    }

    public override void Activate(Guid? userId = null)
    {
        var wasInactive = InactivatedOn is not null;
        base.Activate(userId);

        if (wasInactive && Type == ProfileType.Child)
        {
            AddEvent(new ChildProfileEnabled(Id, HouseholdId));
        }
    }

    public override void Deactivate(Guid? userId = null)
    {
        var wasActive = InactivatedOn is null;
        base.Deactivate(userId);

        if (wasActive && InactivatedOn is not null && Type == ProfileType.Child)
        {
            AddEvent(new ChildProfileDisabled(Id, HouseholdId));
        }
    }

    public void SetPinHash(string pinHash, DateTimeOffset now)
    {
        if (Type != ProfileType.Parent)
        {
            throw new InvalidOperationException("Only parent profiles can set a PIN.");
        }

        if (string.IsNullOrWhiteSpace(pinHash))
        {
            throw new ArgumentException("PIN hash is required.", nameof(pinHash));
        }

        if (pinHash.Length > Rules.PinHashMaxLength)
        {
            throw new ArgumentException(
                $"PIN hash cannot exceed {Rules.PinHashMaxLength} characters.",
                nameof(pinHash));
        }

        var hadPin = !string.IsNullOrWhiteSpace(PinHash);

        PinHash = pinHash;
        PinLastChangedOn = now;
        ResetPinFailures();

        AddEvent(hadPin
            ? new ParentPinChanged(Id, HouseholdId)
            : new ParentPinSet(Id, HouseholdId));
    }

    public void RequestParentPinReset(string email, string resetToken, Guid requestId)
    {
        if (Type != ProfileType.Parent)
        {
            throw new InvalidOperationException("PIN reset requests are only valid for parent profiles.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        if (string.IsNullOrWhiteSpace(resetToken))
        {
            throw new ArgumentException("Reset token is required.", nameof(resetToken));
        }

        if (requestId == Guid.Empty)
        {
            throw new ArgumentException("Request id is required.", nameof(requestId));
        }

        AddEvent(new ParentPinResetRequested(email.Trim(), resetToken, requestId));
    }

    public void CompleteParentPinReset(string email, Guid requestId)
    {
        if (Type != ProfileType.Parent)
        {
            throw new InvalidOperationException("PIN reset completions are only valid for parent profiles.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Email is required.", nameof(email));
        }

        if (requestId == Guid.Empty)
        {
            throw new ArgumentException("Request id is required.", nameof(requestId));
        }

        AddEvent(new ParentPinResetCompleted(Id, HouseholdId, email.Trim(), requestId));
    }

    public void ClearPinLockout()
    {
        PinLockoutEnd = null;
        PinFailedCount = 0;
    }

    public void RecordPinFailure(DateTimeOffset now, int maxAttempts, TimeSpan lockoutDuration)
    {
        if (maxAttempts <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxAttempts), "Max attempts must be greater than 0.");
        }

        PinFailedCount++;

        if (PinFailedCount >= maxAttempts)
        {
            PinLockoutEnd = now.Add(lockoutDuration);
            PinFailedCount = 0;
        }
    }

    public void ResetPinFailures()
    {
        PinFailedCount = 0;
        PinLockoutEnd = null;
    }

    private static Profile Create(Guid householdId, string displayName, ProfileType type)
    {
        if (householdId == Guid.Empty)
        {
            throw new ArgumentException("Household id is required.", nameof(householdId));
        }

        var profile = new Profile
        {
            Id = Guid.CreateVersion7(),
            HouseholdId = householdId,
            DisplayName = NormalizeName(displayName),
            Type = type
        };

        return profile;
    }

    private static string NormalizeName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Display name is required.", nameof(displayName));
        }

        var trimmed = displayName.Trim();
        if (trimmed.Length > Rules.NameMaxLength)
        {
            throw new ArgumentException($"Display name cannot exceed {Rules.NameMaxLength} characters.", nameof(displayName));
        }

        return trimmed;
    }

    public static class Rules
    {
        public const int NameMaxLength = 80;
        public const int PinHashMaxLength = 512;
    }
}
