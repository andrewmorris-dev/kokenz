using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

public sealed class Promotion : EntityWithAuditAndStatus<Guid>
{
    public Guid PlanId { get; private set; }
    public PlanChannel Channel { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public string Note { get; private set; } = string.Empty;
    public DateTimeOffset? StartsOn { get; private set; }
    public DateTimeOffset? EndsOn { get; private set; }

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

    public override void Activate(Guid? userId = null)
    {
        var wasInactive = InactivatedOn is not null;
        base.Activate(userId);

        if (wasInactive && InactivatedOn is null)
        {
            AddEvent(new PromotionActivated(Id, PlanId));
        }
    }

    public override void Deactivate(Guid? userId = null)
    {
        var wasActive = InactivatedOn is null;
        base.Deactivate(userId);

        if (wasActive && InactivatedOn is not null)
        {
            AddEvent(new PromotionDeactivated(Id, PlanId));
        }
    }

    public static class Rules
    {
        public const int LabelMaxLength = 80;
        public const int NoteMaxLength = 256;
    }
}
