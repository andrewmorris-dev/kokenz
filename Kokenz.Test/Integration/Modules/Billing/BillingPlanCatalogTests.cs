using System.Net;
using System.Net.Http.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Shared.Billing.Plans;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Integration.Modules.Billing;

[Collection("Seeder")]
public sealed class BillingPlanCatalogTests
{
    private readonly TestFixture _fixture;

    public BillingPlanCatalogTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GetPlansFiltersByChannelAndActiveWindow()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        var planPriceIds = new List<Guid>();
        var promotionIds = new List<Guid>();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var activeStart = now.AddDays(-1);
        var activeEnd = now.AddDays(5);
        var futureStart = activeEnd;

        try
        {
            planId = await CreatePlanAsync(client);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();

                var activeWebPrice = PlanPrice.Create(
                    planId.Value,
                    PlanInterval.Monthly,
                    PlanChannel.Web,
                    "USD",
                    1299,
                    PaymentProvider.Stripe,
                    "prod_web",
                    "price_web",
                    activeStart,
                    activeEnd);
                db.PlanPrices.Add(activeWebPrice);
                planPriceIds.Add(activeWebPrice.Id);

                var futureWebPrice = PlanPrice.Create(
                    planId.Value,
                    PlanInterval.Monthly,
                    PlanChannel.Web,
                    "USD",
                    1399,
                    PaymentProvider.Stripe,
                    "prod_web_future",
                    "price_web_future",
                    futureStart,
                    null);
                db.PlanPrices.Add(futureWebPrice);
                planPriceIds.Add(futureWebPrice.Id);

                var iosPrice = PlanPrice.Create(
                    planId.Value,
                    PlanInterval.Monthly,
                    PlanChannel.Ios,
                    "USD",
                    1499,
                    PaymentProvider.Apple,
                    "prod_ios",
                    null,
                    activeStart,
                    activeEnd);
                db.PlanPrices.Add(iosPrice);
                planPriceIds.Add(iosPrice.Id);

                var activeWebPromo = Promotion.Create(
                    planId.Value,
                    PlanChannel.Web,
                    "Limited",
                    "Save now",
                    activeStart,
                    activeEnd);
                db.Promotions.Add(activeWebPromo);
                promotionIds.Add(activeWebPromo.Id);

                var expiredWebPromo = Promotion.Create(
                    planId.Value,
                    PlanChannel.Web,
                    "Expired",
                    "Past deal",
                    activeStart.AddDays(-10),
                    activeStart.AddDays(-5));
                db.Promotions.Add(expiredWebPromo);
                promotionIds.Add(expiredWebPromo.Id);

                var iosPromo = Promotion.Create(
                    planId.Value,
                    PlanChannel.Ios,
                    "iOS Only",
                    "Mobile deal",
                    activeStart,
                    activeEnd);
                db.Promotions.Add(iosPromo);
                promotionIds.Add(iosPromo.Id);

                await db.SaveChangesAsync();
            }

            var response = await client.GetAsync("/api/billing/plans?channel=web");
            var responseBody = await response.Content.ReadAsStringAsync();
            response.StatusCode.ShouldBe(HttpStatusCode.OK, responseBody);
            var payload = await response.Content.ReadFromJsonAsync<GetPlans.Response>();
            payload.ShouldNotBeNull();

            var plan = payload!.Plans.Single(candidate => candidate.Id == planId);
            plan.Prices.Count.ShouldBe(1);
            plan.Prices[0].Provider.ShouldBe("stripe");
            plan.Prices[0].StartsOn.ShouldBe(activeStart);
            plan.Prices[0].EndsOn.ShouldBe(activeEnd);

            plan.Promotions.Count.ShouldBe(1);
            plan.Promotions[0].Label.ShouldBe("Limited");
            plan.Promotions[0].Channel.ShouldBe("web");
        }
        finally
        {
            await CleanupAsync(planId, planPriceIds, promotionIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GetPlansInvalidChannelReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.GetAsync("/api/billing/plans?channel=pluto");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private async Task<Guid> CreatePlanAsync(HttpClient client)
    {
        var key = $"plan-{Guid.NewGuid():N}";
        var response = await client.PostAsJsonAsync(
            "/api/billing/plans",
            new CreatePlan.Request(key, "Plan Alpha", "subscription", 7, false));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<CreatePlan.Response>();
        payload.ShouldNotBeNull();
        return payload!.PlanId;
    }

    private async Task CleanupAsync(Guid? planId, IReadOnlyCollection<Guid> planPriceIds, IReadOnlyCollection<Guid> promotionIds)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        if (promotionIds.Count > 0)
        {
            var promotions = await db.Promotions.IgnoreQueryFilters()
                .Where(promotion => promotionIds.Contains(promotion.Id))
                .ToListAsync();
            db.Promotions.RemoveRange(promotions);
        }

        if (planPriceIds.Count > 0)
        {
            var prices = await db.PlanPrices.IgnoreQueryFilters()
                .Where(price => planPriceIds.Contains(price.Id))
                .ToListAsync();
            db.PlanPrices.RemoveRange(prices);
        }

        if (planId.HasValue)
        {
            var plan = await db.Plans.IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == planId.Value);
            if (plan is not null)
            {
                db.Plans.Remove(plan);
            }
        }

        await db.SaveChangesAsync();
    }

    private static DateTimeOffset TrimToSeconds(DateTimeOffset value)
    {
        return new DateTimeOffset(
            value.Year,
            value.Month,
            value.Day,
            value.Hour,
            value.Minute,
            value.Second,
            value.Offset);
    }
}
