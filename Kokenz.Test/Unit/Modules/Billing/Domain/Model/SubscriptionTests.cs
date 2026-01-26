using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Billing.Domain.Model;

public static class SubscriptionTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        public static IEnumerable<object[]> StatusCases => new[]
        {
            new object[] { SubscriptionStatus.Trialing, typeof(SubscriptionTrialStarted) },
            new object[] { SubscriptionStatus.Active, typeof(SubscriptionActivated) },
            new object[] { SubscriptionStatus.PastDue, typeof(SubscriptionPastDue) },
            new object[] { SubscriptionStatus.Canceled, typeof(SubscriptionCanceled) },
            new object[] { SubscriptionStatus.Expired, typeof(SubscriptionExpired) }
        };

        [Theory]
        [MemberData(nameof(StatusCases))]
        public void RaiseStatusEventForInitialStatus(SubscriptionStatus status, Type expectedEventType)
        {
            var userId = Guid.NewGuid();
            var planId = Guid.NewGuid();
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddDays(30);
            DateTimeOffset? canceledOn = status == SubscriptionStatus.Canceled ? startsOn.AddDays(1) : null;

            var subscription = Subscription.Create(
                userId,
                planId,
                PaymentProvider.Stripe,
                " sub_1 ",
                status,
                startsOn,
                endsOn,
                canceledOn);

            subscription.UserId.ShouldBe(userId);
            subscription.PlanId.ShouldBe(planId);
            subscription.Provider.ShouldBe(PaymentProvider.Stripe);
            subscription.ProviderSubscriptionId.ShouldBe("sub_1");
            subscription.Status.ShouldBe(status);
            subscription.CurrentPeriodStartsOn.ShouldBe(startsOn);
            subscription.CurrentPeriodEndsOn.ShouldBe(endsOn);
            subscription.CanceledOn.ShouldBe(canceledOn);

            var evt = subscription.Events.ShouldHaveSingleItem();
            evt.GetType().ShouldBe(expectedEventType);

            switch (evt)
            {
                case SubscriptionTrialStarted trial:
                    AssertCommonFields(trial, subscription);
                    break;
                case SubscriptionActivated active:
                    AssertCommonFields(active, subscription);
                    break;
                case SubscriptionPastDue pastDue:
                    AssertCommonFields(pastDue, subscription);
                    break;
                case SubscriptionCanceled canceled:
                    AssertCommonFields(canceled, subscription);
                    canceled.CanceledOn.ShouldBe(canceledOn);
                    break;
                case SubscriptionExpired expired:
                    AssertCommonFields(expired, subscription);
                    break;
                default:
                    throw new InvalidOperationException("Unexpected subscription event.");
            }
        }

        [Fact]
        public void ThrowWhenUserIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Subscription.Create(
                Guid.Empty,
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                "sub",
                SubscriptionStatus.Active,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddDays(1),
                null));
        }

        [Fact]
        public void ThrowWhenPlanIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Subscription.Create(
                Guid.NewGuid(),
                Guid.Empty,
                PaymentProvider.Stripe,
                "sub",
                SubscriptionStatus.Active,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddDays(1),
                null));
        }

        [Fact]
        public void ThrowWhenProviderIsMissing()
        {
            Should.Throw<ArgumentException>(() => Subscription.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.None,
                "sub",
                SubscriptionStatus.Active,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddDays(1),
                null));
        }

        [Fact]
        public void ThrowWhenProviderSubscriptionIdIsMissing()
        {
            Should.Throw<ArgumentException>(() => Subscription.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                " ",
                SubscriptionStatus.Active,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddDays(1),
                null));
        }

        [Fact]
        public void ThrowWhenProviderSubscriptionIdIsTooLong()
        {
            var longId = new string('x', Subscription.Rules.ProviderIdMaxLength + 1);

            Should.Throw<ArgumentException>(() => Subscription.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                longId,
                SubscriptionStatus.Active,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddDays(1),
                null));
        }

        [Fact]
        public void ThrowWhenPeriodIsInvalid()
        {
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddMinutes(-1);

            Should.Throw<ArgumentException>(() => Subscription.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                "sub",
                SubscriptionStatus.Active,
                startsOn,
                endsOn,
                null));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class StatusShould
    {
        [Fact]
        public void RaiseEventsWhenStatusChanges()
        {
            var subscription = CreateSubscription(SubscriptionStatus.Trialing);
            subscription.ClearEvents();
            var canceledOn = DateTimeOffset.UtcNow.AddDays(2);

            subscription.UpdateStatus(SubscriptionStatus.Canceled, canceledOn);

            subscription.Status.ShouldBe(SubscriptionStatus.Canceled);
            subscription.CanceledOn.ShouldBe(canceledOn);

            subscription.Events.OfType<SubscriptionCanceled>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.SubscriptionId.ShouldBe(subscription.Id);
                    evt.UserId.ShouldBe(subscription.UserId);
                    evt.PlanId.ShouldBe(subscription.PlanId);
                    evt.Provider.ShouldBe(subscription.Provider);
                    evt.ProviderSubscriptionId.ShouldBe(subscription.ProviderSubscriptionId);
                    evt.CurrentPeriodStartsOn.ShouldBe(subscription.CurrentPeriodStartsOn);
                    evt.CurrentPeriodEndsOn.ShouldBe(subscription.CurrentPeriodEndsOn);
                    evt.CanceledOn.ShouldBe(canceledOn);
                });
        }

        [Fact]
        public void NoopWhenStatusIsUnchanged()
        {
            var subscription = CreateSubscription(SubscriptionStatus.Active);
            subscription.ClearEvents();

            subscription.UpdateStatus(SubscriptionStatus.Active, null);

            subscription.Events.ShouldBeEmpty();
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class PeriodShould
    {
        [Fact]
        public void RaiseEventWhenPeriodChanges()
        {
            var subscription = CreateSubscription(SubscriptionStatus.Active);
            subscription.ClearEvents();
            var startsOn = DateTimeOffset.UtcNow.AddDays(10);
            var endsOn = startsOn.AddDays(30);

            subscription.UpdatePeriod(startsOn, endsOn);

            subscription.CurrentPeriodStartsOn.ShouldBe(startsOn);
            subscription.CurrentPeriodEndsOn.ShouldBe(endsOn);

            subscription.Events.OfType<SubscriptionRenewed>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.SubscriptionId.ShouldBe(subscription.Id);
                    evt.UserId.ShouldBe(subscription.UserId);
                    evt.PlanId.ShouldBe(subscription.PlanId);
                    evt.Provider.ShouldBe(subscription.Provider);
                    evt.ProviderSubscriptionId.ShouldBe(subscription.ProviderSubscriptionId);
                    evt.CurrentPeriodStartsOn.ShouldBe(startsOn);
                    evt.CurrentPeriodEndsOn.ShouldBe(endsOn);
                });
        }

        [Fact]
        public void NoopWhenPeriodIsUnchanged()
        {
            var subscription = CreateSubscription(SubscriptionStatus.Active);
            subscription.ClearEvents();

            subscription.UpdatePeriod(subscription.CurrentPeriodStartsOn, subscription.CurrentPeriodEndsOn);

            subscription.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenPeriodIsInvalid()
        {
            var subscription = CreateSubscription(SubscriptionStatus.Active);
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddMinutes(-1);

            Should.Throw<ArgumentException>(() => subscription.UpdatePeriod(startsOn, endsOn));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class PlanShould
    {
        [Fact]
        public void RaiseEventWhenPlanChanges()
        {
            var subscription = CreateSubscription(SubscriptionStatus.Active);
            subscription.ClearEvents();
            var previousPlanId = subscription.PlanId;
            var newPlanId = Guid.NewGuid();

            subscription.ChangePlan(newPlanId);

            subscription.PlanId.ShouldBe(newPlanId);
            subscription.Events.OfType<SubscriptionPlanChanged>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.SubscriptionId.ShouldBe(subscription.Id);
                    evt.UserId.ShouldBe(subscription.UserId);
                    evt.PreviousPlanId.ShouldBe(previousPlanId);
                    evt.NewPlanId.ShouldBe(newPlanId);
                    evt.Provider.ShouldBe(subscription.Provider);
                    evt.ProviderSubscriptionId.ShouldBe(subscription.ProviderSubscriptionId);
                });
        }

        [Fact]
        public void NoopWhenPlanIsUnchanged()
        {
            var subscription = CreateSubscription(SubscriptionStatus.Active);
            var currentPlanId = subscription.PlanId;
            subscription.ClearEvents();

            subscription.ChangePlan(currentPlanId);

            subscription.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenPlanIdIsEmpty()
        {
            var subscription = CreateSubscription(SubscriptionStatus.Active);

            Should.Throw<ArgumentException>(() => subscription.ChangePlan(Guid.Empty));
        }
    }

    private static Subscription CreateSubscription(SubscriptionStatus status)
    {
        var startsOn = DateTimeOffset.UtcNow;
        var endsOn = startsOn.AddDays(30);
        DateTimeOffset? canceledOn = status == SubscriptionStatus.Canceled ? startsOn.AddDays(1) : null;

        return Subscription.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            PaymentProvider.Stripe,
            "sub_1",
            status,
            startsOn,
            endsOn,
            canceledOn);
    }

    private static void AssertCommonFields(SubscriptionTrialStarted evt, Subscription subscription)
    {
        evt.SubscriptionId.ShouldBe(subscription.Id);
        evt.UserId.ShouldBe(subscription.UserId);
        evt.PlanId.ShouldBe(subscription.PlanId);
        evt.Provider.ShouldBe(subscription.Provider);
        evt.ProviderSubscriptionId.ShouldBe(subscription.ProviderSubscriptionId);
        evt.CurrentPeriodStartsOn.ShouldBe(subscription.CurrentPeriodStartsOn);
        evt.CurrentPeriodEndsOn.ShouldBe(subscription.CurrentPeriodEndsOn);
    }

    private static void AssertCommonFields(SubscriptionActivated evt, Subscription subscription)
    {
        evt.SubscriptionId.ShouldBe(subscription.Id);
        evt.UserId.ShouldBe(subscription.UserId);
        evt.PlanId.ShouldBe(subscription.PlanId);
        evt.Provider.ShouldBe(subscription.Provider);
        evt.ProviderSubscriptionId.ShouldBe(subscription.ProviderSubscriptionId);
        evt.CurrentPeriodStartsOn.ShouldBe(subscription.CurrentPeriodStartsOn);
        evt.CurrentPeriodEndsOn.ShouldBe(subscription.CurrentPeriodEndsOn);
    }

    private static void AssertCommonFields(SubscriptionPastDue evt, Subscription subscription)
    {
        evt.SubscriptionId.ShouldBe(subscription.Id);
        evt.UserId.ShouldBe(subscription.UserId);
        evt.PlanId.ShouldBe(subscription.PlanId);
        evt.Provider.ShouldBe(subscription.Provider);
        evt.ProviderSubscriptionId.ShouldBe(subscription.ProviderSubscriptionId);
        evt.CurrentPeriodStartsOn.ShouldBe(subscription.CurrentPeriodStartsOn);
        evt.CurrentPeriodEndsOn.ShouldBe(subscription.CurrentPeriodEndsOn);
    }

    private static void AssertCommonFields(SubscriptionCanceled evt, Subscription subscription)
    {
        evt.SubscriptionId.ShouldBe(subscription.Id);
        evt.UserId.ShouldBe(subscription.UserId);
        evt.PlanId.ShouldBe(subscription.PlanId);
        evt.Provider.ShouldBe(subscription.Provider);
        evt.ProviderSubscriptionId.ShouldBe(subscription.ProviderSubscriptionId);
        evt.CurrentPeriodStartsOn.ShouldBe(subscription.CurrentPeriodStartsOn);
        evt.CurrentPeriodEndsOn.ShouldBe(subscription.CurrentPeriodEndsOn);
    }

    private static void AssertCommonFields(SubscriptionExpired evt, Subscription subscription)
    {
        evt.SubscriptionId.ShouldBe(subscription.Id);
        evt.UserId.ShouldBe(subscription.UserId);
        evt.PlanId.ShouldBe(subscription.PlanId);
        evt.Provider.ShouldBe(subscription.Provider);
        evt.ProviderSubscriptionId.ShouldBe(subscription.ProviderSubscriptionId);
        evt.CurrentPeriodStartsOn.ShouldBe(subscription.CurrentPeriodStartsOn);
        evt.CurrentPeriodEndsOn.ShouldBe(subscription.CurrentPeriodEndsOn);
    }
}
