using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

/// <summary>
/// Represents a promotion (display copy) associated with a plan for a given channel.
/// </summary>
/// <remarks>
/// Promotions are used to display marketing copy (label + note) alongside plan pricing during selection and checkout.
/// Promotions do not change pricing; they control what message is shown and when (via an optional start/end window).
/// </remarks>
public sealed class Promotion : EntityWithAuditAndStatus<Guid>
{
    public Guid PlanId { get; private set; }
    public PlanChannel Channel { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public string Note { get; private set; } = string.Empty;
    public DateTimeOffset? StartsOn { get; private set; }
    public DateTimeOffset? EndsOn { get; private set; }

    /// <summary>
    /// Creates a new promotion and emits a <see cref="PromotionCreated"/> domain event.
    /// </summary>
    public static Promotion Create(
        Guid planId,
        PlanChannel channel,
        string label,
        string note,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn)
    {
        return CreateInternal(
            Guid.CreateVersion7(),
            planId,
            channel,
            label,
            note,
            startsOn,
            endsOn);
    }

    internal static Promotion CreateSeeded(
        Guid id,
        Guid planId,
        PlanChannel channel,
        string label,
        string note,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn)
    {
        return CreateInternal(
            id,
            planId,
            channel,
            label,
            note,
            startsOn,
            endsOn);
    }

    private static Promotion CreateInternal(
        Guid id,
        Guid planId,
        PlanChannel channel,
        string label,
        string note,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Promotion id is required.", nameof(id));
        }

        if (planId == Guid.Empty)
        {
            throw new ArgumentException("Plan id is required.", nameof(planId));
        }

        if (string.IsNullOrWhiteSpace(label))
        {
            throw new ArgumentException("Promotion label is required.", nameof(label));
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            throw new ArgumentException("Promotion note is required.", nameof(note));
        }

        var trimmedLabel = label.Trim();
        if (trimmedLabel.Length > Rules.LabelMaxLength)
        {
            throw new ArgumentException($"Promotion label cannot exceed {Rules.LabelMaxLength} characters.", nameof(label));
        }

        var trimmedNote = note.Trim();
        if (trimmedNote.Length > Rules.NoteMaxLength)
        {
            throw new ArgumentException($"Promotion note cannot exceed {Rules.NoteMaxLength} characters.", nameof(note));
        }

        if (startsOn.HasValue && endsOn.HasValue && startsOn > endsOn)
        {
            throw new ArgumentException("StartsOn must be earlier than EndsOn.", nameof(startsOn));
        }

        return new Promotion
        {
            Id = id,
            PlanId = planId,
            Channel = channel,
            Label = trimmedLabel,
            Note = trimmedNote,
            StartsOn = startsOn,
            EndsOn = endsOn
        }.WithEvent();
    }

    private Promotion WithEvent()
    {
        AddEvent(new PromotionCreated(
            Id,
            PlanId,
            Channel,
            Label,
            Note,
            StartsOn,
            EndsOn));

        return this;
    }

    /// <summary>
    /// Updates the promotion label/note and emits a <see cref="PromotionCopyUpdated"/> domain event when changed.
    /// </summary>
    public void UpdateCopy(string label, string note)
    {
        if (string.IsNullOrWhiteSpace(label))
        {
            throw new ArgumentException("Promotion label is required.", nameof(label));
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            throw new ArgumentException("Promotion note is required.", nameof(note));
        }

        var trimmedLabel = label.Trim();
        if (trimmedLabel.Length > Rules.LabelMaxLength)
        {
            throw new ArgumentException($"Promotion label cannot exceed {Rules.LabelMaxLength} characters.", nameof(label));
        }

        var trimmedNote = note.Trim();
        if (trimmedNote.Length > Rules.NoteMaxLength)
        {
            throw new ArgumentException($"Promotion note cannot exceed {Rules.NoteMaxLength} characters.", nameof(note));
        }

        if (Label == trimmedLabel && Note == trimmedNote)
        {
            return;
        }

        Label = trimmedLabel;
        Note = trimmedNote;

        AddEvent(new PromotionCopyUpdated(Id, PlanId, Label, Note));
    }

    /// <summary>
    /// Updates the promotion availability window and emits a <see cref="PromotionWindowChanged"/> domain event when changed.
    /// </summary>
    public void UpdateWindow(DateTimeOffset? startsOn, DateTimeOffset? endsOn)
    {
        if (startsOn.HasValue && endsOn.HasValue && startsOn > endsOn)
        {
            throw new ArgumentException("StartsOn must be earlier than EndsOn.", nameof(startsOn));
        }

        if (StartsOn == startsOn && EndsOn == endsOn)
        {
            return;
        }

        StartsOn = startsOn;
        EndsOn = endsOn;

        AddEvent(new PromotionWindowChanged(Id, PlanId, StartsOn, EndsOn));
    }

    /// <summary>
    /// Activates the promotion and emits a <see cref="PromotionActivated"/> domain event when transitioning from inactive to active.
    /// </summary>
    public override void Activate(Guid? userId = null)
    {
        var wasInactive = InactivatedOn is not null;
        base.Activate(userId);

        if (wasInactive && InactivatedOn is null)
        {
            AddEvent(new PromotionActivated(Id, PlanId));
        }
    }

    /// <summary>
    /// Deactivates the promotion and emits a <see cref="PromotionDeactivated"/> domain event when transitioning from active to inactive.
    /// </summary>
    public override void Deactivate(Guid? userId = null)
    {
        var wasActive = InactivatedOn is null;
        base.Deactivate(userId);

        if (wasActive && InactivatedOn is not null)
        {
            AddEvent(new PromotionDeactivated(Id, PlanId));
        }
    }

    /// <summary>
    /// Validation limits for promotion fields.
    /// </summary>
    public static class Rules
    {
        public const int LabelMaxLength = 80;
        public const int NoteMaxLength = 256;
    }
}
