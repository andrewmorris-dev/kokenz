using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Test.Unit.Modules.Billing.Domain.Model;

public static class PlanPriceTests
{
    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class CreateShould
    {
        [Fact]
        public void TrimInputInitializeStateAndRaiseEvent()
        {
            var planId = Guid.NewGuid();
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddDays(30);

            var price = PlanPrice.Create(
                planId,
                PlanInterval.Monthly,
                PlanChannel.Web,
                " usd ",
                1299,
                PaymentProvider.Stripe,
                " prod_1 ",
                " price_1 ",
                startsOn,
                endsOn);

            price.PlanId.ShouldBe(planId);
            price.Interval.ShouldBe(PlanInterval.Monthly);
            price.Channel.ShouldBe(PlanChannel.Web);
            price.Currency.ShouldBe("USD");
            price.AmountCents.ShouldBe(1299);
            price.Provider.ShouldBe(PaymentProvider.Stripe);
            price.ProviderProductId.ShouldBe("prod_1");
            price.ProviderPriceId.ShouldBe("price_1");
            price.StartsOn.ShouldBe(startsOn);
            price.EndsOn.ShouldBe(endsOn);

            var created = price.Events.OfType<PlanPriceCreated>().ShouldHaveSingleItem();
            created.PlanPriceId.ShouldBe(price.Id);
            created.PlanId.ShouldBe(planId);
            created.Interval.ShouldBe(PlanInterval.Monthly);
            created.Channel.ShouldBe(PlanChannel.Web);
            created.Currency.ShouldBe("USD");
            created.AmountCents.ShouldBe(1299);
            created.Provider.ShouldBe(PaymentProvider.Stripe);
            created.ProviderProductId.ShouldBe("prod_1");
            created.ProviderPriceId.ShouldBe("price_1");
            created.StartsOn.ShouldBe(startsOn);
            created.EndsOn.ShouldBe(endsOn);
        }

        [Fact]
        public void AllowFreePricesWithoutProvider()
        {
            var price = PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "usd",
                0,
                PaymentProvider.None,
                null,
                null,
                null,
                null);

            price.Provider.ShouldBe(PaymentProvider.None);
            price.AmountCents.ShouldBe(0);
        }

        [Fact]
        public void ThrowWhenPlanIdIsEmpty()
        {
            Should.Throw<ArgumentException>(() => PlanPrice.Create(
                Guid.Empty,
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                100,
                PaymentProvider.Stripe,
                "prod",
                "price",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenCurrencyIsMissing()
        {
            Should.Throw<ArgumentException>(() => PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                " ",
                100,
                PaymentProvider.Stripe,
                "prod",
                "price",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenCurrencyLengthIsInvalid()
        {
            Should.Throw<ArgumentException>(() => PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "US",
                100,
                PaymentProvider.Stripe,
                "prod",
                "price",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenAmountIsNegative()
        {
            Should.Throw<ArgumentOutOfRangeException>(() => PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                -1,
                PaymentProvider.Stripe,
                "prod",
                "price",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenProviderMissingForPaidPrice()
        {
            Should.Throw<ArgumentException>(() => PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                100,
                PaymentProvider.None,
                null,
                null,
                null,
                null));
        }

        [Fact]
        public void ThrowWhenProviderIdsProvidedForNone()
        {
            Should.Throw<ArgumentException>(() => PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                0,
                PaymentProvider.None,
                "prod",
                null,
                null,
                null));
        }

        [Fact]
        public void AllowStripePriceWithoutProviderProductId()
        {
            var price = PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                100,
                PaymentProvider.Stripe,
                null,
                "price",
                null,
                null);

            price.ProviderProductId.ShouldBeNull();
            price.ProviderPriceId.ShouldBe("price");
        }

        [Fact]
        public void AllowStripePriceWithoutPriceId()
        {
            var price = PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                100,
                PaymentProvider.Stripe,
                "prod",
                null,
                null,
                null);

            price.ProviderProductId.ShouldBe("prod");
            price.ProviderPriceId.ShouldBeNull();
        }

        [Fact]
        public void ThrowWhenProviderIdsAreTooLong()
        {
            var longId = new string('x', PlanPrice.Rules.ProviderIdMaxLength + 1);

            Should.Throw<ArgumentException>(() => PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                100,
                PaymentProvider.Stripe,
                longId,
                "price",
                null,
                null));
        }

        [Fact]
        public void ThrowWhenWindowIsInvalid()
        {
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddDays(-1);

            Should.Throw<ArgumentException>(() => PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                100,
                PaymentProvider.Stripe,
                "prod",
                "price",
                startsOn,
                endsOn));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ProviderIdsShould
    {
        [Fact]
        public void UpdateProviderIdsAndRaiseEvent()
        {
            var price = CreateStripePrice();
            price.ClearEvents();

            price.UpdateProviderIds("prod_2", "price_2");

            price.ProviderProductId.ShouldBe("prod_2");
            price.ProviderPriceId.ShouldBe("price_2");

            price.Events.OfType<PlanPriceProviderLinked>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.PlanPriceId.ShouldBe(price.Id);
                    evt.PlanId.ShouldBe(price.PlanId);
                    evt.Provider.ShouldBe(PaymentProvider.Stripe);
                    evt.ProviderProductId.ShouldBe("prod_2");
                    evt.ProviderPriceId.ShouldBe("price_2");
                });
        }

        [Fact]
        public void NoopWhenProviderIdsAreUnchanged()
        {
            var price = CreateStripePrice();
            price.ClearEvents();

            price.UpdateProviderIds(price.ProviderProductId, price.ProviderPriceId);

            price.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenProviderIdsProvidedForNone()
        {
            var price = PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                0,
                PaymentProvider.None,
                null,
                null,
                null,
                null);

            Should.Throw<ArgumentException>(() => price.UpdateProviderIds("prod", "price"));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class WindowShould
    {
        [Fact]
        public void UpdateWindowAndRaiseEvent()
        {
            var price = CreateStripePrice();
            price.ClearEvents();
            var startsOn = DateTimeOffset.UtcNow.AddDays(1);
            var endsOn = startsOn.AddDays(30);

            price.UpdateDates(startsOn, endsOn);

            price.StartsOn.ShouldBe(startsOn);
            price.EndsOn.ShouldBe(endsOn);

            price.Events.OfType<PlanPriceWindowChanged>().ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(evt =>
                {
                    evt.PlanPriceId.ShouldBe(price.Id);
                    evt.PlanId.ShouldBe(price.PlanId);
                    evt.StartsOn.ShouldBe(startsOn);
                    evt.EndsOn.ShouldBe(endsOn);
                });
        }

        [Fact]
        public void NoopWhenWindowIsUnchanged()
        {
            var price = CreateStripePrice();
            price.ClearEvents();

            price.UpdateDates(price.StartsOn, price.EndsOn);

            price.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenWindowIsInvalid()
        {
            var price = CreateStripePrice();
            var startsOn = DateTimeOffset.UtcNow;
            var endsOn = startsOn.AddDays(-1);

            Should.Throw<ArgumentException>(() => price.UpdateDates(startsOn, endsOn));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class PricingShould
    {
        [Fact]
        public void UpdatePricing()
        {
            var price = CreateStripePrice();
            price.ClearEvents();

            price.UpdatePricing("eur", 999);

            price.Currency.ShouldBe("EUR");
            price.AmountCents.ShouldBe(999);
            price.Events.ShouldBeEmpty();
        }

        [Fact]
        public void ThrowWhenCurrencyIsInvalid()
        {
            var price = CreateStripePrice();

            Should.Throw<ArgumentException>(() => price.UpdatePricing("EU", 100));
        }

        [Fact]
        public void ThrowWhenAmountIsNegative()
        {
            var price = CreateStripePrice();

            Should.Throw<ArgumentOutOfRangeException>(() => price.UpdatePricing("USD", -5));
        }

        [Fact]
        public void ThrowWhenProviderIsMissingForPaidAmount()
        {
            var price = PlanPrice.Create(
                Guid.NewGuid(),
                PlanInterval.Monthly,
                PlanChannel.Web,
                "USD",
                0,
                PaymentProvider.None,
                null,
                null,
                null,
                null);

            Should.Throw<ArgumentException>(() => price.UpdatePricing("USD", 500));
        }
    }

    [Trait(TraitName.Category, TraitCategory.Unit)]
    public sealed class ActivationShould
    {
        [Fact]
        public void RaiseEventsWhenDeactivatedAndActivated()
        {
            var price = CreateStripePrice();
            price.ClearEvents();

            price.Deactivate();

            price.InactivatedOn.ShouldNotBeNull();
            price.Events.OfType<PlanPriceDeactivated>().ShouldHaveSingleItem()
                .PlanPriceId.ShouldBe(price.Id);

            price.ClearEvents();
            price.Activate();

            price.InactivatedOn.ShouldBeNull();
            price.Events.OfType<PlanPriceActivated>().ShouldHaveSingleItem()
                .PlanPriceId.ShouldBe(price.Id);
        }

        [Fact]
        public void NoopWhenAlreadyInactiveOrActive()
        {
            var price = CreateStripePrice();
            price.Deactivate();

            price.ClearEvents();
            price.Deactivate();

            price.Events.ShouldBeEmpty();

            price.Activate();
            price.ClearEvents();
            price.Activate();

            price.Events.ShouldBeEmpty();
        }
    }

    private static PlanPrice CreateStripePrice()
    {
        return PlanPrice.Create(
            Guid.NewGuid(),
            PlanInterval.Monthly,
            PlanChannel.Web,
            "USD",
            1299,
            PaymentProvider.Stripe,
            "prod_1",
            "price_1",
            null,
            null);
    }
}
