using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Billing.Domain.Model;

public static class EntitlementTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        public static IEnumerable<object[]> StatusCases => new[]
        {
            new object[] { EntitlementStatus.Trial, typeof(EntitlementTrialStarted) },
            new object[] { EntitlementStatus.Active, typeof(EntitlementActivated) },
            new object[] { EntitlementStatus.Expired, typeof(EntitlementExpired) },
            new object[] { EntitlementStatus.Revoked, typeof(EntitlementRevoked) }
        };

        [Theory]
        [MemberData(nameof(StatusCases))]
        public void RaiseStatusEventForInitialStatus(EntitlementStatus status, Type expectedEventType)
        {
            var userId = Guid.NewGuid();
            var planId = Guid.NewGuid();
            var effectiveOn = DateTimeOffset.UtcNow;
            var expiresOn = effectiveOn.AddDays(7);

            var entitlement = Entitlement.Create(
                userId,
                planId,
                status,
                PaymentProvider.Stripe,
                " source_1 ",
                effectiveOn,
                expiresOn,
                isLifetime: false);

            entitlement.UserId.ShouldBe(userId);
            entitlement.PlanId.ShouldBe(planId);
            entitlement.Status.ShouldBe(status);
            entitlement.SourceProvider.ShouldBe(PaymentProvider.Stripe);
            entitlement.SourceId.ShouldBe("source_1");
            entitlement.EffectiveOn.ShouldBe(effectiveOn);
            entitlement.ExpiresOn.ShouldBe(expiresOn);
            entitlement.IsLifetime.ShouldBeFalse();

            var evt = entitlement.Events.ShouldHaveSingleItem();
            evt.GetType().ShouldBe(expectedEventType);

            switch (evt)
            {
                case EntitlementTrialStarted trial:
                    AssertCommonFields(trial, entitlement);
                    break;
                case EntitlementActivated active:
                    AssertCommonFields(active, entitlement);
                    break;
                case EntitlementExpired expired:
                    AssertCommonFields(expired, entitlement);
                    break;
                case EntitlementRevoked revoked:
                    AssertCommonFields(revoked, entitlement);
                    break;
                default:
                    throw new InvalidOperationException("Unexpected entitlement event.");
            }
        }

        [Fact]
        public void ThrowWhenUserIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Entitlement.Create(
                Guid.Empty,
                Guid.NewGuid(),
                EntitlementStatus.Active,
                PaymentProvider.Stripe,
                null,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddDays(1),
                isLifetime: false));
        }

        [Fact]
        public void ThrowWhenPlanIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Entitlement.Create(
                Guid.NewGuid(),
                Guid.Empty,
                EntitlementStatus.Active,
                PaymentProvider.Stripe,
                null,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddDays(1),
                isLifetime: false));
        }

        [Fact]
        public void ThrowWhenEffectiveOnIsInvalid()
        {
            Should.Throw<ArgumentException>(() => Entitlement.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                EntitlementStatus.Active,
                PaymentProvider.Stripe,
                null,
                default,
                DateTimeOffset.UtcNow.AddDays(1),
                isLifetime: false));
        }

        [Fact]
        public void ThrowWhenExpirationIsBeforeEffective()
        {
            var effectiveOn = DateTimeOffset.UtcNow;
            var expiresOn = effectiveOn.AddMinutes(-1);

            Should.Throw<ArgumentException>(() => Entitlement.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                EntitlementStatus.Active,
                PaymentProvider.Stripe,
                null,
                effectiveOn,
                expiresOn,
                isLifetime: false));
        }

        [Fact]
        public void ThrowWhenLifetimeHasExpiration()
        {
            var effectiveOn = DateTimeOffset.UtcNow;
            var expiresOn = effectiveOn.AddDays(30);

            Should.Throw<ArgumentException>(() => Entitlement.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                EntitlementStatus.Active,
                PaymentProvider.Stripe,
                null,
                effectiveOn,
                expiresOn,
                isLifetime: true));
        }

        [Fact]
        public void ThrowWhenSourceIdIsTooLong()
        {
            var longId = new string('x', Entitlement.Rules.SourceIdMaxLength + 1);

            Should.Throw<ArgumentException>(() => Entitlement.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                EntitlementStatus.Active,
                PaymentProvider.Stripe,
                longId,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow.AddDays(1),
                isLifetime: false));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class StatusShould
    {
        [Fact]
        public void RaiseStatusEventWhenStatusChanges()
        {
            var entitlement = CreateEntitlement(EntitlementStatus.Trial);
            entitlement.ClearEvents();

            entitlement.UpdateStatus(EntitlementStatus.Active, entitlement.ExpiresOn);

            entitlement.Status.ShouldBe(EntitlementStatus.Active);
            entitlement.Events.OfType<EntitlementActivated>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.EntitlementId.ShouldBe(entitlement.Id);
                    evt.UserId.ShouldBe(entitlement.UserId);
                    evt.PlanId.ShouldBe(entitlement.PlanId);
                    evt.Status.ShouldBe(EntitlementStatus.Active);
                    evt.SourceProvider.ShouldBe(entitlement.SourceProvider);
                    evt.SourceId.ShouldBe(entitlement.SourceId);
                    evt.EffectiveOn.ShouldBe(entitlement.EffectiveOn);
                    evt.ExpiresOn.ShouldBe(entitlement.ExpiresOn);
                    evt.IsLifetime.ShouldBe(entitlement.IsLifetime);
                });
        }

        [Fact]
        public void RaiseExpirationEventWhenOnlyExpirationChanges()
        {
            var entitlement = CreateEntitlement(EntitlementStatus.Active);
            entitlement.ClearEvents();
            var newExpiration = entitlement.EffectiveOn.AddDays(30);

            entitlement.UpdateStatus(entitlement.Status, newExpiration);

            entitlement.ExpiresOn.ShouldBe(newExpiration);
            entitlement.Events.OfType<EntitlementExpirationChanged>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.EntitlementId.ShouldBe(entitlement.Id);
                    evt.UserId.ShouldBe(entitlement.UserId);
                    evt.PlanId.ShouldBe(entitlement.PlanId);
                    evt.Status.ShouldBe(entitlement.Status);
                    evt.ExpiresOn.ShouldBe(newExpiration);
                });
        }

        [Fact]
        public void NoopWhenStatusAndExpirationAreUnchanged()
        {
            var entitlement = CreateEntitlement(EntitlementStatus.Active);
            entitlement.ClearEvents();

            entitlement.UpdateStatus(entitlement.Status, entitlement.ExpiresOn);

            entitlement.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenExpirationIsBeforeEffective()
        {
            var entitlement = CreateEntitlement(EntitlementStatus.Active);
            var invalidExpiration = entitlement.EffectiveOn.AddMinutes(-1);

            Should.Throw<ArgumentException>(() => entitlement.UpdateStatus(entitlement.Status, invalidExpiration));
        }

        [Fact]
        public void ThrowWhenLifetimeHasExpiration()
        {
            var entitlement = Entitlement.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                EntitlementStatus.Active,
                PaymentProvider.Stripe,
                null,
                DateTimeOffset.UtcNow,
                null,
                isLifetime: true);

            Should.Throw<ArgumentException>(() => entitlement.UpdateStatus(entitlement.Status, DateTimeOffset.UtcNow.AddDays(1)));
        }
    }

    private static Entitlement CreateEntitlement(EntitlementStatus status)
    {
        var effectiveOn = DateTimeOffset.UtcNow;
        var expiresOn = effectiveOn.AddDays(7);

        return Entitlement.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            status,
            PaymentProvider.Stripe,
            "source_1",
            effectiveOn,
            expiresOn,
            isLifetime: false);
    }

    private static void AssertCommonFields(EntitlementTrialStarted evt, Entitlement entitlement)
    {
        evt.EntitlementId.ShouldBe(entitlement.Id);
        evt.UserId.ShouldBe(entitlement.UserId);
        evt.PlanId.ShouldBe(entitlement.PlanId);
        evt.Status.ShouldBe(entitlement.Status);
        evt.SourceProvider.ShouldBe(entitlement.SourceProvider);
        evt.SourceId.ShouldBe(entitlement.SourceId);
        evt.EffectiveOn.ShouldBe(entitlement.EffectiveOn);
        evt.ExpiresOn.ShouldBe(entitlement.ExpiresOn);
        evt.IsLifetime.ShouldBe(entitlement.IsLifetime);
    }

    private static void AssertCommonFields(EntitlementActivated evt, Entitlement entitlement)
    {
        evt.EntitlementId.ShouldBe(entitlement.Id);
        evt.UserId.ShouldBe(entitlement.UserId);
        evt.PlanId.ShouldBe(entitlement.PlanId);
        evt.Status.ShouldBe(entitlement.Status);
        evt.SourceProvider.ShouldBe(entitlement.SourceProvider);
        evt.SourceId.ShouldBe(entitlement.SourceId);
        evt.EffectiveOn.ShouldBe(entitlement.EffectiveOn);
        evt.ExpiresOn.ShouldBe(entitlement.ExpiresOn);
        evt.IsLifetime.ShouldBe(entitlement.IsLifetime);
    }

    private static void AssertCommonFields(EntitlementExpired evt, Entitlement entitlement)
    {
        evt.EntitlementId.ShouldBe(entitlement.Id);
        evt.UserId.ShouldBe(entitlement.UserId);
        evt.PlanId.ShouldBe(entitlement.PlanId);
        evt.Status.ShouldBe(entitlement.Status);
        evt.SourceProvider.ShouldBe(entitlement.SourceProvider);
        evt.SourceId.ShouldBe(entitlement.SourceId);
        evt.EffectiveOn.ShouldBe(entitlement.EffectiveOn);
        evt.ExpiresOn.ShouldBe(entitlement.ExpiresOn);
        evt.IsLifetime.ShouldBe(entitlement.IsLifetime);
    }

    private static void AssertCommonFields(EntitlementRevoked evt, Entitlement entitlement)
    {
        evt.EntitlementId.ShouldBe(entitlement.Id);
        evt.UserId.ShouldBe(entitlement.UserId);
        evt.PlanId.ShouldBe(entitlement.PlanId);
        evt.Status.ShouldBe(entitlement.Status);
        evt.SourceProvider.ShouldBe(entitlement.SourceProvider);
        evt.SourceId.ShouldBe(entitlement.SourceId);
        evt.EffectiveOn.ShouldBe(entitlement.EffectiveOn);
        evt.ExpiresOn.ShouldBe(entitlement.ExpiresOn);
        evt.IsLifetime.ShouldBe(entitlement.IsLifetime);
    }
}
