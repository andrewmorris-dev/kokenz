using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Integration.Modules.Billing;

[Collection("Seeder")]
public sealed class BillingSeederTests
{
    private readonly TestFixture _fixture;

    public BillingSeederTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SeederIsIdempotent()
    {
        await _fixture.SeedAsync<Seeder>();

        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var initialPlans = await db.Plans.IgnoreQueryFilters().CountAsync();
            var initialPrices = await db.PlanPrices.IgnoreQueryFilters().CountAsync();
            var initialPromotions = await db.Promotions.IgnoreQueryFilters().CountAsync();

            initialPlans.ShouldBeGreaterThan(0);
            initialPrices.ShouldBeGreaterThan(0);
            initialPromotions.ShouldBeGreaterThan(0);

            await _fixture.SeedAsync<Seeder>();

            var finalPlans = await db.Plans.IgnoreQueryFilters().CountAsync();
            var finalPrices = await db.PlanPrices.IgnoreQueryFilters().CountAsync();
            var finalPromotions = await db.Promotions.IgnoreQueryFilters().CountAsync();

            finalPlans.ShouldBe(initialPlans);
            finalPrices.ShouldBe(initialPrices);
            finalPromotions.ShouldBe(initialPromotions);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SeederSetsDefaultPlanAndChannelProviders()
    {
        await _fixture.SeedAsync<Seeder>();

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var familyPlusPlan = await db.Plans.IgnoreQueryFilters()
            .SingleAsync(plan => plan.Key == "family-plus");
        familyPlusPlan.IsDefault.ShouldBeTrue();

        foreach (var channel in new[] { PlanChannel.Web, PlanChannel.Ios, PlanChannel.Android })
        {
            var expectedProvider = channel switch
            {
                PlanChannel.Web => PaymentProvider.Stripe,
                PlanChannel.Ios => PaymentProvider.Apple,
                PlanChannel.Android => PaymentProvider.Google,
                _ => PaymentProvider.Stripe
            };

            var monthlyPrice = await db.PlanPrices.IgnoreQueryFilters()
                .SingleAsync(price =>
                    price.PlanId == familyPlusPlan.Id &&
                    price.Channel == channel &&
                    price.Interval == PlanInterval.Monthly);
            monthlyPrice.Provider.ShouldBe(expectedProvider);

            var promotion = await db.Promotions.IgnoreQueryFilters()
                .SingleAsync(promo =>
                    promo.PlanId == familyPlusPlan.Id &&
                    promo.Channel == channel &&
                    promo.Label == "Best value");
            promotion.Note.ShouldBe("Save with annual billing.");
        }
    }
}
