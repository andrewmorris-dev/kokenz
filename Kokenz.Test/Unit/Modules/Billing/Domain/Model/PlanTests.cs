using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Billing.Domain.Model;

public static class PlanTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void TrimInputInitializeStateAndRaiseEvent()
        {
            var plan = Plan.Create(" free ", " Free Plan ", PlanType.Subscription, 7, true);

            plan.Key.ShouldBe("free");
            plan.DisplayName.ShouldBe("Free Plan");
            plan.Type.ShouldBe(PlanType.Subscription);
            plan.TrialDays.ShouldBe(7);
            plan.IsDefault.ShouldBeTrue();

            var created = plan.Events.OfType<PlanCreated>().ShouldHaveSingleItem();
            created.PlanId.ShouldBe(plan.Id);
            created.Key.ShouldBe("free");
            created.DisplayName.ShouldBe("Free Plan");
            created.Type.ShouldBe(PlanType.Subscription);
            created.TrialDays.ShouldBe(7);
            created.IsDefault.ShouldBeTrue();
        }

        [Fact]
        public void ThrowWhenKeyIsMissing()
        {
            Should.Throw<ArgumentException>(() => Plan.Create("  ", "Plan", PlanType.Subscription, 0, false));
        }

        [Fact]
        public void ThrowWhenDisplayNameIsMissing()
        {
            Should.Throw<ArgumentException>(() => Plan.Create("plan", "  ", PlanType.Subscription, 0, false));
        }

        [Fact]
        public void ThrowWhenTrialDaysIsNegative()
        {
            Should.Throw<ArgumentOutOfRangeException>(() => Plan.Create("plan", "Plan", PlanType.Subscription, -1, false));
        }

        [Fact]
        public void ThrowWhenKeyIsTooLong()
        {
            var key = new string('k', Plan.Rules.KeyMaxLength + 1);

            Should.Throw<ArgumentException>(() => Plan.Create(key, "Plan", PlanType.Subscription, 0, false));
        }

        [Fact]
        public void ThrowWhenDisplayNameIsTooLong()
        {
            var displayName = new string('d', Plan.Rules.DisplayNameMaxLength + 1);

            Should.Throw<ArgumentException>(() => Plan.Create("plan", displayName, PlanType.Subscription, 0, false));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class RenameShould
    {
        [Fact]
        public void UpdateDisplayNameAndRaiseEvent()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 0, false);
            plan.ClearEvents();

            plan.Rename(" Plan Plus ");

            plan.DisplayName.ShouldBe("Plan Plus");
            plan.Events.OfType<PlanRenamed>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.PlanId.ShouldBe(plan.Id);
                    evt.DisplayName.ShouldBe("Plan Plus");
                });
        }

        [Fact]
        public void NoopWhenDisplayNameIsUnchanged()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 0, false);
            plan.ClearEvents();

            plan.Rename("Plan");

            plan.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenDisplayNameIsMissing()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 0, false);

            Should.Throw<ArgumentException>(() => plan.Rename(" "));
        }

        [Fact]
        public void ThrowWhenDisplayNameIsTooLong()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 0, false);
            var displayName = new string('d', Plan.Rules.DisplayNameMaxLength + 1);

            Should.Throw<ArgumentException>(() => plan.Rename(displayName));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class TrialDaysShould
    {
        [Fact]
        public void UpdateTrialDaysAndRaiseEvent()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 0, false);
            plan.ClearEvents();

            plan.SetTrialDays(14);

            plan.TrialDays.ShouldBe(14);
            plan.Events.OfType<PlanTrialDaysChanged>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.PlanId.ShouldBe(plan.Id);
                    evt.TrialDays.ShouldBe(14);
                });
        }

        [Fact]
        public void NoopWhenTrialDaysIsUnchanged()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 7, false);
            plan.ClearEvents();

            plan.SetTrialDays(7);

            plan.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenTrialDaysIsNegative()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 0, false);

            Should.Throw<ArgumentOutOfRangeException>(() => plan.SetTrialDays(-1));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ActivationShould
    {
        [Fact]
        public void RaiseEventsWhenDeactivatedAndActivated()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 0, false);
            plan.ClearEvents();

            plan.Deactivate();

            plan.InactivatedOn.ShouldNotBeNull();
            plan.Events.OfType<PlanDeactivated>().ShouldHaveSingleItem()
                .PlanId.ShouldBe(plan.Id);

            plan.ClearEvents();
            plan.Activate();

            plan.InactivatedOn.ShouldBeNull();
            plan.Events.OfType<PlanActivated>().ShouldHaveSingleItem()
                .PlanId.ShouldBe(plan.Id);
        }

        [Fact]
        public void NoopWhenAlreadyInactiveOrActive()
        {
            var plan = Plan.Create("plan", "Plan", PlanType.Subscription, 0, false);
            plan.Deactivate();

            plan.ClearEvents();
            plan.Deactivate();

            plan.Events.ShouldBeEmpty();

            plan.Activate();
            plan.ClearEvents();
            plan.Activate();

            plan.Events.ShouldBeEmpty();
        }
    }
}
