using System.Net;
using System.Net.Http.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Shared.Billing.Plans;
using Kokenz.Web.Shared.Billing.Prices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SharedPlanCreated = Kokenz.Web.Shared.Billing.Plans.Events.PlanCreated;
using SharedPlanPriceActivated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceActivated;
using SharedPlanPriceCreated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceCreated;
using SharedPlanPriceDeactivated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceDeactivated;
using SharedPlanPriceProviderLinked = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceProviderLinked;
using SharedPlanPriceWindowChanged = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceWindowChanged;

namespace Kokenz.Test.Integration.Modules.Billing;

[Collection("Seeder")]
public sealed class BillingPlanPriceCommandTests
{
    private readonly TestFixture _fixture;

    public BillingPlanPriceCommandTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceCreatesPriceAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "web",
                    "USD",
                    1299,
                    "stripe",
                    "prod_1",
                    "price_1",
                    null,
                    null));

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var payload = await response.Content.ReadFromJsonAsync<CreatePlanPrice.Response>();
            payload.ShouldNotBeNull();
            planPriceId = payload!.PlanPriceId;

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var price = await db.PlanPrices.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == planPriceId);
            planId.ShouldNotBeNull();
            price.PlanId.ShouldBe(planId.Value);
            price.Interval.ShouldBe(PlanInterval.Monthly);
            price.Channel.ShouldBe(PlanChannel.Web);
            price.Currency.ShouldBe("USD");
            price.AmountCents.ShouldBe(1299);
            price.Provider.ShouldBe(PaymentProvider.Stripe);
            price.ProviderProductId.ShouldBe("prod_1");
            price.ProviderPriceId.ShouldBe("price_1");

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceCreated>(
                db,
                evt => evt.PlanPriceId == planPriceId);
            outbox.Event.ShouldNotBeNull();
            planId.ShouldNotBeNull();
            outbox.Event!.PlanId.ShouldBe(planId.Value);
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceMissingPlanReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsJsonAsync(
            $"/api/billing/plans/{Guid.NewGuid():D}/prices",
            new CreatePlanPrice.Request(
                Guid.NewGuid(),
                "monthly",
                "web",
                "USD",
                1299,
                "stripe",
                "prod_1",
                "price_1",
                null,
                null));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceInvalidIntervalReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        var key = $"plan-{Guid.NewGuid():N}";
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            var response = await client.PostAsJsonAsync(
                "/api/billing/plans",
                new CreatePlan.Request(key, "Lifetime", "oneTime", 0, false));

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var payload = await response.Content.ReadFromJsonAsync<CreatePlan.Response>();
            payload.ShouldNotBeNull();
            planId = payload!.PlanId;

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                    db,
                    evt => evt.PlanId == planId);
                outboxMessageId = outbox.MessageId;
            }

            var priceResponse = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "web",
                    "USD",
                    1299,
                    "stripe",
                    "prod_1",
                    "price_1",
                    null,
                    null));

            priceResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, null, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceInvalidChannelReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                    db,
                    evt => evt.PlanId == planId);
                outboxMessageId = outbox.MessageId;
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "mars",
                    "USD",
                    1299,
                    "stripe",
                    "prod_1",
                    "price_1",
                    null,
                    null));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, null, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceInvalidProviderReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                    db,
                    evt => evt.PlanId == planId);
                outboxMessageId = outbox.MessageId;
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "web",
                    "USD",
                    1299,
                    "unknown",
                    "prod_1",
                    "price_1",
                    null,
                    null));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, null, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPricePaidWithNoProviderReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                    db,
                    evt => evt.PlanId == planId);
                outboxMessageId = outbox.MessageId;
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "web",
                    "USD",
                    1299,
                    "none",
                    null,
                    null,
                    null,
                    null));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, null, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceMissingProviderProductIdCreatesPrice()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            planId = await CreatePlanAsync(client);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                    db,
                    evt => evt.PlanId == planId);
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "web",
                    "USD",
                    1299,
                    "stripe",
                    null,
                    "price_1",
                    null,
                    null));

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var payload = await response.Content.ReadFromJsonAsync<CreatePlanPrice.Response>();
            payload.ShouldNotBeNull();
            planPriceId = payload!.PlanPriceId;

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var price = await db.PlanPrices.AsNoTracking()
                    .SingleAsync(candidate => candidate.Id == planPriceId);
                price.ProviderProductId.ShouldBeNull();
                price.ProviderPriceId.ShouldBe("price_1");

                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceCreated>(
                    db,
                    evt => evt.PlanPriceId == planPriceId);
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, null, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceMissingStripePriceIdCreatesPrice()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            planId = await CreatePlanAsync(client);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                    db,
                    evt => evt.PlanId == planId);
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "web",
                    "USD",
                    1299,
                    "stripe",
                    "prod_1",
                    null,
                    null,
                    null));

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var payload = await response.Content.ReadFromJsonAsync<CreatePlanPrice.Response>();
            payload.ShouldNotBeNull();
            planPriceId = payload!.PlanPriceId;

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var price = await db.PlanPrices.AsNoTracking()
                    .SingleAsync(candidate => candidate.Id == planPriceId);
                price.ProviderProductId.ShouldBe("prod_1");
                price.ProviderPriceId.ShouldBeNull();

                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceCreated>(
                    db,
                    evt => evt.PlanPriceId == planPriceId);
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, null, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceInvalidWindowReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        long? outboxMessageId = null;
        var startsOn = TrimToSeconds(DateTimeOffset.UtcNow.AddDays(3));
        var endsOn = startsOn.AddDays(-1);

        try
        {
            planId = await CreatePlanAsync(client);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                    db,
                    evt => evt.PlanId == planId);
                outboxMessageId = outbox.MessageId;
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "web",
                    "USD",
                    1299,
                    "stripe",
                    "prod_1",
                    "price_1",
                    startsOn,
                    endsOn));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, null, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceOverlappingWindowReturnsConflict()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        var outboxMessageIds = new List<long>();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var firstStartsOn = now.AddDays(-1);
        var firstEndsOn = now.AddDays(5);
        var overlapStartsOn = now.AddDays(1);
        var overlapEndsOn = now.AddDays(10);

        try
        {
            planId = await CreatePlanAsync(client);

            planPriceId = await CreatePlanPriceAsync(
                client,
                planId.Value,
                firstStartsOn,
                firstEndsOn,
                outboxMessageIds);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/prices",
                new CreatePlanPrice.Request(
                    planId.Value,
                    "monthly",
                    "web",
                    "USD",
                    1399,
                    "stripe",
                    "prod_2",
                    "price_2",
                    overlapStartsOn,
                    overlapEndsOn));

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }
        finally
        {
            var planPriceIds = planPriceId.HasValue ? new[] { planPriceId.Value } : Array.Empty<Guid>();
            await CleanupAsync(planId, planPriceIds, null, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanPriceAdjacentWindowAllows()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? firstPriceId = null;
        Guid? secondPriceId = null;
        var outboxMessageIds = new List<long>();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var firstStartsOn = now.AddDays(-1);
        var firstEndsOn = now.AddDays(1);
        var secondStartsOn = firstEndsOn;
        var secondEndsOn = now.AddDays(10);

        try
        {
            planId = await CreatePlanAsync(client);

            firstPriceId = await CreatePlanPriceAsync(
                client,
                planId.Value,
                firstStartsOn,
                firstEndsOn,
                outboxMessageIds);

            secondPriceId = await CreatePlanPriceAsync(
                client,
                planId.Value,
                secondStartsOn,
                secondEndsOn,
                outboxMessageIds,
                "prod_2",
                "price_2");
        }
        finally
        {
            var planPriceIds = new List<Guid>();
            if (firstPriceId.HasValue)
            {
                planPriceIds.Add(firstPriceId.Value);
            }

            if (secondPriceId.HasValue)
            {
                planPriceIds.Add(secondPriceId.Value);
            }

            await CleanupAsync(planId, planPriceIds, null, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetPlanPriceWindowOverlappingReturnsConflict()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? firstPriceId = null;
        Guid? secondPriceId = null;
        var outboxMessageIds = new List<long>();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var firstStartsOn = now.AddDays(-10);
        var firstEndsOn = now.AddDays(-5);
        var secondStartsOn = now.AddDays(5);
        var secondEndsOn = now.AddDays(10);
        var overlapStartsOn = now.AddDays(-8);
        var overlapEndsOn = now.AddDays(-6);

        try
        {
            planId = await CreatePlanAsync(client);

            firstPriceId = await CreatePlanPriceAsync(
                client,
                planId.Value,
                firstStartsOn,
                firstEndsOn,
                outboxMessageIds);

            secondPriceId = await CreatePlanPriceAsync(
                client,
                planId.Value,
                secondStartsOn,
                secondEndsOn,
                outboxMessageIds);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/prices/{secondPriceId:D}/window",
                new SetPlanPriceWindow.Request(secondPriceId.Value, overlapStartsOn, overlapEndsOn));

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }
        finally
        {
            var planPriceIds = new List<Guid>();
            if (firstPriceId.HasValue)
            {
                planPriceIds.Add(firstPriceId.Value);
            }

            if (secondPriceId.HasValue)
            {
                planPriceIds.Add(secondPriceId.Value);
            }

            await CleanupAsync(planId, planPriceIds, null, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task LinkPlanPriceProviderUpdatesIdsAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);
            planPriceId = await CreatePlanPriceAsync(client, planId.Value);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/prices/{planPriceId:D}/provider",
                new LinkPlanPriceProvider.Request(planPriceId.Value, "prod_2", "price_2"));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var price = await db.PlanPrices.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == planPriceId);
            price.ProviderProductId.ShouldBe("prod_2");
            price.ProviderPriceId.ShouldBe("price_2");

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceProviderLinked>(
                db,
                evt => evt.PlanPriceId == planPriceId && evt.ProviderProductId == "prod_2");
            outbox.Event.ShouldNotBeNull();
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task LinkPlanPriceProviderNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsJsonAsync(
            $"/api/billing/prices/{Guid.NewGuid():D}/provider",
            new LinkPlanPriceProvider.Request(Guid.NewGuid(), "prod_1", "price_1"));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task LinkPlanPriceProviderMissingStripePriceIdReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);
            planPriceId = await CreatePlanPriceAsync(client, planId.Value);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceCreated>(
                    db,
                    evt => evt.PlanPriceId == planPriceId);
                outboxMessageId = outbox.MessageId;
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/prices/{planPriceId:D}/provider",
                new LinkPlanPriceProvider.Request(planPriceId.Value, "prod_2", null));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetPlanPriceWindowUpdatesAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        long? outboxMessageId = null;
        var startsOn = TrimToSeconds(DateTimeOffset.UtcNow.AddDays(1));
        var endsOn = startsOn.AddDays(10);

        try
        {
            planId = await CreatePlanAsync(client);
            planPriceId = await CreatePlanPriceAsync(client, planId.Value);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/prices/{planPriceId:D}/window",
                new SetPlanPriceWindow.Request(planPriceId.Value, startsOn, endsOn));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var price = await db.PlanPrices.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == planPriceId);
            price.StartsOn.ShouldBe(startsOn);
            price.EndsOn.ShouldBe(endsOn);

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceWindowChanged>(
                db,
                evt => evt.PlanPriceId == planPriceId && evt.StartsOn == startsOn);
            outbox.Event.ShouldNotBeNull();
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetPlanPriceWindowInvalidRangeReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        long? outboxMessageId = null;
        var startsOn = TrimToSeconds(DateTimeOffset.UtcNow.AddDays(5));
        var endsOn = startsOn.AddDays(-1);

        try
        {
            planId = await CreatePlanAsync(client);
            planPriceId = await CreatePlanPriceAsync(client, planId.Value);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceCreated>(
                    db,
                    evt => evt.PlanPriceId == planPriceId);
                outboxMessageId = outbox.MessageId;
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/prices/{planPriceId:D}/window",
                new SetPlanPriceWindow.Request(planPriceId.Value, startsOn, endsOn));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetPlanPriceWindowNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();
        var startsOn = TrimToSeconds(DateTimeOffset.UtcNow.AddDays(1));
        var endsOn = startsOn.AddDays(1);

        var response = await client.PostAsJsonAsync(
            $"/api/billing/prices/{Guid.NewGuid():D}/window",
            new SetPlanPriceWindow.Request(Guid.NewGuid(), startsOn, endsOn));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ActivateAndDeactivatePlanPriceEmitEvents()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            planId = await CreatePlanAsync(client);
            planPriceId = await CreatePlanPriceAsync(client, planId.Value);

            var deactivateResponse = await client.PostAsync(
                $"/api/billing/prices/{planPriceId:D}/deactivate",
                null);
            deactivateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var price = await db.PlanPrices.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == planPriceId);
                price.InactivatedOn.ShouldNotBeNull();

                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceDeactivated>(
                    db,
                    evt => evt.PlanPriceId == planPriceId);
                outbox.Event.ShouldNotBeNull();
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }

            var activateResponse = await client.PostAsync(
                $"/api/billing/prices/{planPriceId:D}/activate",
                null);
            activateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var price = await db.PlanPrices.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == planPriceId);
                price.InactivatedOn.ShouldBeNull();

                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceActivated>(
                    db,
                    evt => evt.PlanPriceId == planPriceId);
                outbox.Event.ShouldNotBeNull();
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, null, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ActivatePlanPriceNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsync(
            $"/api/billing/prices/{Guid.NewGuid():D}/activate",
            null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task DeactivatePlanPriceNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsync(
            $"/api/billing/prices/{Guid.NewGuid():D}/deactivate",
            null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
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

    private async Task<Guid> CreatePlanPriceAsync(HttpClient client, Guid planId)
    {
        var response = await client.PostAsJsonAsync(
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
                null));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<CreatePlanPrice.Response>();
        payload.ShouldNotBeNull();
        return payload!.PlanPriceId;
    }

    private async Task<Guid> CreatePlanPriceAsync(
        HttpClient client,
        Guid planId,
        DateTimeOffset? startsOn,
        DateTimeOffset? endsOn,
        ICollection<long>? outboxMessageIds,
        string providerProductId = "prod_1",
        string providerPriceId = "price_1")
    {
        var response = await client.PostAsJsonAsync(
            $"/api/billing/plans/{planId:D}/prices",
            new CreatePlanPrice.Request(
                planId,
                "monthly",
                "web",
                "USD",
                1299,
                "stripe",
                providerProductId,
                providerPriceId,
                startsOn,
                endsOn));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<CreatePlanPrice.Response>();
        payload.ShouldNotBeNull();
        var planPriceId = payload!.PlanPriceId;

        if (outboxMessageIds is not null)
        {
            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceCreated>(
                db,
                evt => evt.PlanPriceId == planPriceId);
            if (outbox.MessageId.HasValue)
            {
                outboxMessageIds.Add(outbox.MessageId.Value);
            }
        }

        return planPriceId;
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

    private Task CleanupAsync(Guid? planId, Guid? planPriceId, Guid? promotionId, long? outboxMessageId)
    {
        var outboxMessageIds = outboxMessageId.HasValue
            ? new[] { outboxMessageId.Value }
            : Array.Empty<long>();

        return CleanupAsync(planId, planPriceId, promotionId, outboxMessageIds);
    }

    private Task CleanupAsync(Guid? planId, Guid? planPriceId, Guid? promotionId, IReadOnlyCollection<long> outboxMessageIds)
    {
        var planPriceIds = planPriceId.HasValue
            ? new[] { planPriceId.Value }
            : Array.Empty<Guid>();

        return CleanupAsync(planId, planPriceIds, promotionId, outboxMessageIds);
    }

    private async Task CleanupAsync(
        Guid? planId,
        IReadOnlyCollection<Guid> planPriceIds,
        Guid? promotionId,
        IReadOnlyCollection<long> outboxMessageIds)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        if (outboxMessageIds.Count > 0)
        {
            var messages = await db.OutboxMessages
                .Where(message => outboxMessageIds.Contains(message.Id))
                .ToListAsync();
            db.OutboxMessages.RemoveRange(messages);
        }

        if (planPriceIds.Count > 0)
        {
            var prices = await db.PlanPrices.IgnoreQueryFilters()
                .Where(candidate => planPriceIds.Contains(candidate.Id))
                .ToListAsync();
            db.PlanPrices.RemoveRange(prices);
        }

        if (promotionId.HasValue)
        {
            var promotion = await db.Promotions.IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == promotionId.Value);
            if (promotion is not null)
            {
                db.Promotions.Remove(promotion);
            }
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
}

