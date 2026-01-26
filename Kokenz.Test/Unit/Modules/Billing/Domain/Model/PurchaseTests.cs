using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Billing.Domain.Model;

public static class PurchaseTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void TrimInputInitializeStateAndRaiseEvent()
        {
            var userId = Guid.NewGuid();
            var planId = Guid.NewGuid();
            var purchasedOn = DateTimeOffset.UtcNow;

            var purchase = Purchase.Create(userId, planId, PaymentProvider.Apple, " receipt_1 ", purchasedOn);

            purchase.UserId.ShouldBe(userId);
            purchase.PlanId.ShouldBe(planId);
            purchase.Provider.ShouldBe(PaymentProvider.Apple);
            purchase.ProviderPurchaseId.ShouldBe("receipt_1");
            purchase.PurchasedOn.ShouldBe(purchasedOn);

            purchase.Events.OfType<PurchaseCompleted>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.PurchaseId.ShouldBe(purchase.Id);
                    evt.UserId.ShouldBe(userId);
                    evt.PlanId.ShouldBe(planId);
                    evt.Provider.ShouldBe(PaymentProvider.Apple);
                    evt.ProviderPurchaseId.ShouldBe("receipt_1");
                    evt.PurchasedOn.ShouldBe(purchasedOn);
                });
        }

        [Fact]
        public void ThrowWhenUserIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Purchase.Create(
                Guid.Empty,
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                "receipt",
                DateTimeOffset.UtcNow));
        }

        [Fact]
        public void ThrowWhenPlanIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => Purchase.Create(
                Guid.NewGuid(),
                Guid.Empty,
                PaymentProvider.Stripe,
                "receipt",
                DateTimeOffset.UtcNow));
        }

        [Fact]
        public void ThrowWhenProviderIsMissing()
        {
            Should.Throw<ArgumentException>(() => Purchase.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.None,
                "receipt",
                DateTimeOffset.UtcNow));
        }

        [Fact]
        public void ThrowWhenProviderPurchaseIdIsMissing()
        {
            Should.Throw<ArgumentException>(() => Purchase.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                " ",
                DateTimeOffset.UtcNow));
        }

        [Fact]
        public void ThrowWhenProviderPurchaseIdIsTooLong()
        {
            var longId = new string('x', Purchase.Rules.ProviderIdMaxLength + 1);

            Should.Throw<ArgumentException>(() => Purchase.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                longId,
                DateTimeOffset.UtcNow));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class RevokeShould
    {
        [Fact]
        public void RaiseEventWhenRevoked()
        {
            var purchase = Purchase.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                "receipt",
                DateTimeOffset.UtcNow);
            purchase.ClearEvents();

            var revokedOn = DateTimeOffset.UtcNow.AddDays(1);
            purchase.Revoke(revokedOn);

            purchase.RevokedOn.ShouldBe(revokedOn);
            purchase.Events.OfType<PurchaseRevoked>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.PurchaseId.ShouldBe(purchase.Id);
                    evt.RevokedOn.ShouldBe(revokedOn);
                });
        }

        [Fact]
        public void ThrowWhenRevokedOnIsInvalid()
        {
            var purchase = Purchase.Create(
                Guid.NewGuid(),
                Guid.NewGuid(),
                PaymentProvider.Stripe,
                "receipt",
                DateTimeOffset.UtcNow);

            Should.Throw<ArgumentException>(() => purchase.Revoke(default));
        }
    }
}
