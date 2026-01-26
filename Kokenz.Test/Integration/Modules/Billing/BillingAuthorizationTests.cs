using System.Net;
using System.Net.Http.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Shared.Billing.Plans;
using Kokenz.Web.Shared.Billing.Prices;
using Kokenz.Web.Shared.Billing.Promotions;

namespace Kokenz.Test.Integration.Modules.Billing;

[Collection("Seeder")]
public sealed class BillingAuthorizationTests
{
    private readonly TestFixture _fixture;

    public BillingAuthorizationTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ProtectedEndpointsRequireAuthentication(HttpMethod method, string url, object? body)
    {
        var client = _fixture.CreateClient();
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("X-Test-Auth-Result", "none");

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await client.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(ProtectedEndpoints))]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ProtectedEndpointsRequireAdminRole(HttpMethod method, string url, object? body)
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "user");
        var request = new HttpRequestMessage(method, url);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await client.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task GetPlansAllowsAnonymous()
    {
        var client = _fixture.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/billing/plans");
        request.Headers.Add("X-Test-Auth-Result", "none");

        var response = await client.SendAsync(request);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    public static IEnumerable<object?[]> ProtectedEndpoints()
    {
        var planId = Guid.NewGuid();
        var priceId = Guid.NewGuid();
        var promotionId = Guid.NewGuid();

        yield return new object?[]
        {
            HttpMethod.Post,
            "/api/billing/plans",
            new CreatePlan.Request("plan-test", "Plan Test", "subscription", 7, false)
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/plans/{planId:D}/rename",
            new RenamePlan.Request(planId, "Plan Rename")
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/plans/{planId:D}/trial-days",
            new SetPlanTrialDays.Request(planId, 7)
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/plans/{planId:D}/default",
            null
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/plans/{planId:D}/activate",
            null
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/plans/{planId:D}/deactivate",
            null
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/plans/{planId:D}/prices",
            new CreatePlanPrice.Request(
                planId,
                "monthly",
                "web",
                "USD",
                1299,
                "stripe",
                "prod_1",
                "price_1",
                null,
                null)
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/prices/{priceId:D}/provider",
            new LinkPlanPriceProvider.Request(priceId, "prod_1", "price_1")
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/prices/{priceId:D}/window",
            new SetPlanPriceWindow.Request(priceId, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1))
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/prices/{priceId:D}/activate",
            null
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/prices/{priceId:D}/deactivate",
            null
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/plans/{planId:D}/promotions",
            new CreatePromotion.Request(
                planId,
                "web",
                "Best Value",
                "Save annually",
                null,
                null)
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/promotions/{promotionId:D}/copy",
            new UpdatePromotionCopy.Request(promotionId, "New Label", "New Note")
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/promotions/{promotionId:D}/window",
            new UpdatePromotionWindow.Request(promotionId, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddDays(1))
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/promotions/{promotionId:D}/activate",
            null
        };

        yield return new object?[]
        {
            HttpMethod.Post,
            $"/api/billing/promotions/{promotionId:D}/deactivate",
            null
        };
    }
}
