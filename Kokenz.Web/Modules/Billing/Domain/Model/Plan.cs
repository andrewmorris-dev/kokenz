using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

/// <summary>
/// Represents a billing plan (subscription or one-time) that can be offered to users.
/// </summary>
/// <remarks>
/// A plan is identified by a stable <see cref="Key"/> and has user-facing presentation data such as
/// <see cref="DisplayName"/> and trial settings. Purchasable offers are represented separately as
/// <see cref="PlanPrice"/> records.
/// </remarks>
public sealed class Plan : EntityWithAuditAndStatus<Guid>
{
    public string Key { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public PlanType Type { get; private set; }
    public int TrialDays { get; private set; }
    public bool IsDefault { get; private set; }

    /// <summary>
    /// Creates a new plan with a generated id and emits a <see cref="PlanCreated"/> domain event.
    /// </summary>
    public static Plan Create(string key, string displayName, PlanType type, int trialDays, bool isDefault)
    {
        return CreateInternal(Guid.CreateVersion7(), key, displayName, type, trialDays, isDefault);
    }

    internal static Plan CreateSeeded(
        Guid id,
        string key,
        string displayName,
        PlanType type,
        int trialDays,
        bool isDefault)
    {
        return CreateInternal(id, key, displayName, type, trialDays, isDefault);
    }

    private static Plan CreateInternal(
        Guid id,
        string key,
        string displayName,
        PlanType type,
        int trialDays,
        bool isDefault)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Plan id is required.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Plan key is required.", nameof(key));
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Plan display name is required.", nameof(displayName));
        }

        if (trialDays < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(trialDays), "Trial days must be 0 or greater.");
        }

        var trimmedKey = key.Trim();
        if (trimmedKey.Length > Rules.KeyMaxLength)
        {
            throw new ArgumentException($"Plan key cannot exceed {Rules.KeyMaxLength} characters.", nameof(key));
        }

        var trimmedDisplayName = displayName.Trim();
        if (trimmedDisplayName.Length > Rules.DisplayNameMaxLength)
        {
            throw new ArgumentException($"Plan display name cannot exceed {Rules.DisplayNameMaxLength} characters.", nameof(displayName));
        }

        var plan = new Plan
        {
            Id = id,
            Key = trimmedKey,
            DisplayName = trimmedDisplayName,
            Type = type,
            TrialDays = trialDays,
            IsDefault = isDefault
        };

        plan.AddEvent(new PlanCreated(plan.Id, plan.Key, plan.DisplayName, plan.Type, plan.TrialDays, plan.IsDefault));

        return plan;
    }

    /// <summary>
    /// Updates the plan display name and emits a <see cref="PlanRenamed"/> domain event when changed.
    /// </summary>
    public void Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Plan display name is required.", nameof(displayName));
        }

        var trimmedDisplayName = displayName.Trim();
        if (trimmedDisplayName.Length > Rules.DisplayNameMaxLength)
        {
            throw new ArgumentException($"Plan display name cannot exceed {Rules.DisplayNameMaxLength} characters.", nameof(displayName));
        }

        if (DisplayName == trimmedDisplayName)
        {
            return;
        }

        DisplayName = trimmedDisplayName;

        AddEvent(new PlanRenamed(Id, DisplayName));
    }

    /// <summary>
    /// Updates the plan trial-days setting and emits a <see cref="PlanTrialDaysChanged"/> domain event when changed.
    /// </summary>
    public void SetTrialDays(int trialDays)
    {
        if (trialDays < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(trialDays), "Trial days must be 0 or greater.");
        }

        if (TrialDays == trialDays)
        {
            return;
        }

        TrialDays = trialDays;

        AddEvent(new PlanTrialDaysChanged(Id, TrialDays));
    }

    /// <summary>
    /// Marks the plan as default (or not default).
    /// </summary>
    /// <remarks>
    /// This method does not emit a default-changed event on its own. The application layer coordinates default plan
    /// updates to ensure only one active plan is default and emits <see cref="DefaultPlanChanged"/> when appropriate.
    /// </remarks>
    public void MarkDefault(bool isDefault)
    {
        IsDefault = isDefault;
    }

    /// <summary>
    /// Activates the plan and emits a <see cref="PlanActivated"/> domain event when transitioning from inactive to active.
    /// </summary>
    public override void Activate(Guid? userId = null)
    {
        var wasInactive = InactivatedOn is not null;
        base.Activate(userId);

        if (wasInactive && InactivatedOn is null)
        {
            AddEvent(new PlanActivated(Id));
        }
    }

    /// <summary>
    /// Deactivates the plan and emits a <see cref="PlanDeactivated"/> domain event when transitioning from active to inactive.
    /// </summary>
    public override void Deactivate(Guid? userId = null)
    {
        var wasActive = InactivatedOn is null;
        base.Deactivate(userId);

        if (wasActive && InactivatedOn is not null)
        {
            AddEvent(new PlanDeactivated(Id));
        }
    }

    /// <summary>
    /// Validation limits for plan fields.
    /// </summary>
    public static class Rules
    {
        public const int KeyMaxLength = 60;
        public const int DisplayNameMaxLength = 100;
    }
}
