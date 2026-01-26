using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Billing.Domain.Model;

public static class PromotionTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void TrimInputInitializeStateAndRaiseEvent()
        {
            var planId = Guid.NewGuid();
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddDays(7);

            var promotion = Promotion.Create(
                planId,
                PlanChannel.Web,
                " Limited ",
                " Save 20% ",
                startsOn,
                endsOn);

            promotion.PlanId.ShouldBe(planId);
            promotion.Channel.ShouldBe(PlanChannel.Web);
            promotion.Label.ShouldBe("Limited");
            promotion.Note.ShouldBe("Save 20%");
            promotion.StartsOn.ShouldBe(startsOn);
            promotion.EndsOn.ShouldBe(endsOn);

            var created = promotion.Events.OfType<PromotionCreated>().ShouldHaveSingleItem();
            created.PromotionId.ShouldBe(promotion.Id);
            created.PlanId.ShouldBe(planId);
            created.Channel.ShouldBe(PlanChannel.Web);
            created.Label.ShouldBe("Limited");
            created.Note.ShouldBe("Save 20%");
            created.StartsOn.ShouldBe(startsOn);
            created.EndsOn.ShouldBe(endsOn);
        }

        [Fact]
        public void ThrowWhenPlanIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Promotion.Create(
                Guid.Empty,
                PlanChannel.Web,
                "Label",
                "Note",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenLabelIsMissing()
        {
            Should.Throw<ArgumentException>(() => Promotion.Create(
                Guid.NewGuid(),
                PlanChannel.Web,
                " ",
                "Note",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenNoteIsMissing()
        {
            Should.Throw<ArgumentException>(() => Promotion.Create(
                Guid.NewGuid(),
                PlanChannel.Web,
                "Label",
                " ",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenLabelIsTooLong()
        {
            var label = new string('l', Promotion.Rules.LabelMaxLength + 1);

            Should.Throw<ArgumentException>(() => Promotion.Create(
                Guid.NewGuid(),
                PlanChannel.Web,
                label,
                "Note",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenNoteIsTooLong()
        {
            var note = new string('n', Promotion.Rules.NoteMaxLength + 1);

            Should.Throw<ArgumentException>(() => Promotion.Create(
                Guid.NewGuid(),
                PlanChannel.Web,
                "Label",
                note,
                null,
                null));
        }

        [Fact]
        public void ThrowWhenWindowIsInvalid()
        {
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddDays(-1);

            Should.Throw<ArgumentException>(() => Promotion.Create(
                Guid.NewGuid(),
                PlanChannel.Web,
                "Label",
                "Note",
                startsOn,
                endsOn));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CopyShould
    {
        [Fact]
        public void UpdateCopyAndRaiseEvent()
        {
            var promotion = CreatePromotion();
            promotion.ClearEvents();

            promotion.UpdateCopy(" New Label ", " New Note ");

            promotion.Label.ShouldBe("New Label");
            promotion.Note.ShouldBe("New Note");

            promotion.Events.OfType<PromotionCopyUpdated>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.PromotionId.ShouldBe(promotion.Id);
                    evt.PlanId.ShouldBe(promotion.PlanId);
                    evt.Label.ShouldBe("New Label");
                    evt.Note.ShouldBe("New Note");
                });
        }

        [Fact]
        public void NoopWhenCopyIsUnchanged()
        {
            var promotion = CreatePromotion();
            promotion.ClearEvents();

            promotion.UpdateCopy(promotion.Label, promotion.Note);

            promotion.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenLabelIsMissing()
        {
            var promotion = CreatePromotion();

            Should.Throw<ArgumentException>(() => promotion.UpdateCopy(" ", "Note"));
        }

        [Fact]
        public void ThrowWhenNoteIsMissing()
        {
            var promotion = CreatePromotion();

            Should.Throw<ArgumentException>(() => promotion.UpdateCopy("Label", " "));
        }

        [Fact]
        public void ThrowWhenLabelIsTooLong()
        {
            var promotion = CreatePromotion();
            var label = new string('l', Promotion.Rules.LabelMaxLength + 1);

            Should.Throw<ArgumentException>(() => promotion.UpdateCopy(label, "Note"));
        }

        [Fact]
        public void ThrowWhenNoteIsTooLong()
        {
            var promotion = CreatePromotion();
            var note = new string('n', Promotion.Rules.NoteMaxLength + 1);

            Should.Throw<ArgumentException>(() => promotion.UpdateCopy("Label", note));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class WindowShould
    {
        [Fact]
        public void UpdateWindowAndRaiseEvent()
        {
            var promotion = CreatePromotion();
            promotion.ClearEvents();
            var startsOn = DateTimeOffset.UtcNow.AddDays(1);
            var endsOn = startsOn.AddDays(5);

            promotion.UpdateWindow(startsOn, endsOn);

            promotion.StartsOn.ShouldBe(startsOn);
            promotion.EndsOn.ShouldBe(endsOn);

            promotion.Events.OfType<PromotionWindowChanged>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.PromotionId.ShouldBe(promotion.Id);
                    evt.PlanId.ShouldBe(promotion.PlanId);
                    evt.StartsOn.ShouldBe(startsOn);
                    evt.EndsOn.ShouldBe(endsOn);
                });
        }

        [Fact]
        public void NoopWhenWindowIsUnchanged()
        {
            var promotion = CreatePromotion();
            promotion.ClearEvents();

            promotion.UpdateWindow(promotion.StartsOn, promotion.EndsOn);

            promotion.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenWindowIsInvalid()
        {
            var promotion = CreatePromotion();
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddDays(-1);

            Should.Throw<ArgumentException>(() => promotion.UpdateWindow(startsOn, endsOn));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ActivationShould
    {
        [Fact]
        public void RaiseEventsWhenDeactivatedAndActivated()
        {
            var promotion = CreatePromotion();
            promotion.ClearEvents();

            promotion.Deactivate();

            promotion.InactivatedOn.ShouldNotBeNull();
            promotion.Events.OfType<PromotionDeactivated>().ShouldHaveSingleItem()
                .PromotionId.ShouldBe(promotion.Id);

            promotion.ClearEvents();
            promotion.Activate();

            promotion.InactivatedOn.ShouldBeNull();
            promotion.Events.OfType<PromotionActivated>().ShouldHaveSingleItem()
                .PromotionId.ShouldBe(promotion.Id);
        }

        [Fact]
        public void NoopWhenAlreadyInactiveOrActive()
        {
            var promotion = CreatePromotion();
            promotion.Deactivate();

            promotion.ClearEvents();
            promotion.Deactivate();

            promotion.Events.ShouldBeEmpty();

            promotion.Activate();
            promotion.ClearEvents();
            promotion.Activate();

            promotion.Events.ShouldBeEmpty();
        }
    }

    private static Promotion CreatePromotion()
    {
        return Promotion.Create(
            Guid.NewGuid(),
            PlanChannel.Web,
            "Limited",
            "Save 20%",
            null,
            null);
    }
}
