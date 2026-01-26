using System.Net;
using System.Net.Http.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Billing.Options;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Platform.Base;
using Kokenz.Web.Platform.Core.Data.Entities;
using Kokenz.Web.Platform.Core.Outbox;
using Kokenz.Web.Shared.Billing.Plans;
using Kokenz.Web.Shared.Billing.Prices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Stripe;
using Xunit.Sdk;
using SharedPlanCreated = Kokenz.Web.Shared.Billing.Plans.Events.PlanCreated;
using SharedPlanPriceCreated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceCreated;
using SharedPlanPriceDeactivated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceDeactivated;

namespace Kokenz.Test.Integration.Modules.Billing;

[Collection("Seeder")]
public sealed class BillingStripeCatalogSyncTests
{
    private const int DefaultAmountCents = 1299;
    private const string PlanKey = "stripe-plan-alpha";
    private readonly TestFixture _fixture;

    public BillingStripeCatalogSyncTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task PlanPriceCreatedWithoutProviderIdsCreatesStripeProductAndPriceAndPersistsIds()
    {
        var config = _fixture.Services.GetRequiredService<IConfiguration>();
        var stripeOptions = GetStripeOptions(config);
        await using var cleanup = new StripeSandboxCleanup(config);

        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);
            planPriceId = await CreateStripePlanPriceAsync(client, planId.Value);

            await ProcessOutboxAsync(typeof(SharedPlanPriceCreated));

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var price = await db.PlanPrices.IgnoreQueryFilters()
                .SingleAsync(candidate => candidate.Id == planPriceId);

            price.ProviderProductId.ShouldNotBeNullOrWhiteSpace();
            price.ProviderPriceId.ShouldNotBeNullOrWhiteSpace();

            cleanup.Track(price.ProviderProductId, price.ProviderPriceId);

            var stripeClient = new StripeClient(stripeOptions.SecretKey);
            var stripePrice = await new PriceService(stripeClient).GetAsync(price.ProviderPriceId);
            stripePrice.ProductId.ShouldBe(price.ProviderProductId);

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceCreated>(
                db,
                evt => evt.PlanPriceId == planPriceId);
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task PlanPriceDeactivatedSetsStripePriceInactive()
    {
        var config = _fixture.Services.GetRequiredService<IConfiguration>();
        var stripeOptions = GetStripeOptions(config);
        await using var cleanup = new StripeSandboxCleanup(config);

        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? planPriceId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            planId = await CreatePlanAsync(client);
            planPriceId = await CreateStripePlanPriceAsync(client, planId.Value);

            await ProcessOutboxAsync(typeof(SharedPlanPriceCreated));

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var price = await db.PlanPrices.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == planPriceId);

                price.ProviderPriceId.ShouldNotBeNullOrWhiteSpace();
                cleanup.Track(price.ProviderProductId, price.ProviderPriceId);

                var createdOutbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceCreated>(
                    db,
                    evt => evt.PlanPriceId == planPriceId);
                if (createdOutbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(createdOutbox.MessageId.Value);
                }
            }

            var deactivateResponse = await client.PostAsync(
                $"/api/billing/prices/{planPriceId:D}/deactivate",
                null);
            deactivateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            await ProcessOutboxAsync(typeof(SharedPlanPriceDeactivated));

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var deactivatedOutbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanPriceDeactivated>(
                    db,
                    evt => evt.PlanPriceId == planPriceId);
                if (deactivatedOutbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(deactivatedOutbox.MessageId.Value);

                    var outboxMessage = await db.OutboxMessages.AsNoTracking()
                        .SingleOrDefaultAsync(message => message.Id == deactivatedOutbox.MessageId.Value);
                    outboxMessage.ShouldNotBeNull();
                    outboxMessage!.Status.ShouldBe(OutboxStatus.Processed, outboxMessage.LastError);
                }

                var price = await db.PlanPrices.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == planPriceId);

                price.InactivatedOn.ShouldNotBeNull();
                price.ProviderPriceId.ShouldNotBeNullOrWhiteSpace();

                var stripeClient = new StripeClient(stripeOptions.SecretKey);
                var stripePrice = await WaitForStripePriceAsync(
                    stripeClient,
                    price.ProviderPriceId,
                    expectedActive: false,
                    TimeSpan.FromSeconds(10));
                stripePrice.Active.ShouldBeFalse();
            }
        }
        finally
        {
            await CleanupAsync(planId, planPriceId, outboxMessageIds);
        }
    }

    private StripeWebhookOptions GetStripeOptions(IConfiguration configuration)
    {
        var options = configuration.GetSection(StripeWebhookOptions.SectionName).Get<StripeWebhookOptions>()
            ?? new StripeWebhookOptions();

        if (string.IsNullOrWhiteSpace(options.SecretKey))
        {
            throw new XunitException("$XunitDynamicSkip$Billing:Stripe:SecretKey is not configured.");
        }

        return options;
    }

    private async Task<Guid> CreatePlanAsync(HttpClient client)
    {
        var key = PlanKey;
        using (var cleanupScope = _fixture.Services.CreateScope())
        {
            var cleanupDb = cleanupScope.ServiceProvider.GetRequiredService<AppDb>();
            var existingPlan = await cleanupDb.Plans.IgnoreQueryFilters()
                .SingleOrDefaultAsync(plan => plan.Key == key);
            if (existingPlan is not null)
            {
                await cleanupDb.PlanPrices.IgnoreQueryFilters()
                    .Where(price => price.PlanId == existingPlan.Id)
                    .ExecuteDeleteAsync();
                await cleanupDb.Promotions.IgnoreQueryFilters()
                    .Where(promotion => promotion.PlanId == existingPlan.Id)
                    .ExecuteDeleteAsync();
                await cleanupDb.Plans.IgnoreQueryFilters()
                    .Where(plan => plan.Id == existingPlan.Id)
                    .ExecuteDeleteAsync();
            }
        }

        var response = await client.PostAsJsonAsync(
            "/api/billing/plans",
            new CreatePlan.Request(key, "Plan Alpha", "subscription", 7, false));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<CreatePlan.Response>();
        payload.ShouldNotBeNull();

        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
            db,
            evt => evt.PlanId == payload!.PlanId);
        if (outbox.MessageId.HasValue)
        {
            db.OutboxMessages.RemoveRange(
                await db.OutboxMessages.Where(message => message.Id == outbox.MessageId.Value).ToListAsync());
            await db.SaveChangesAsync();
        }

        return payload!.PlanId;
    }

    private async Task<Guid> CreateStripePlanPriceAsync(HttpClient client, Guid planId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/billing/plans/{planId:D}/prices",
            new CreatePlanPrice.Request(
                planId,
                "monthly",
                "web",
                "USD",
                DefaultAmountCents,
                "stripe",
                null,
                null,
                null,
                null));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<CreatePlanPrice.Response>();
        payload.ShouldNotBeNull();
        return payload!.PlanPriceId;
    }

    private async Task ProcessOutboxAsync(Type messageType)
    {
        using var scope = _fixture.Services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredService<IOutboxProcessor>();
        var messageTypeName = OutboxEventName.Resolve(messageType);

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var processed = await processor.ProcessBatchAsync(
                25,
                TimeSpan.FromSeconds(30),
                new[] { messageTypeName },
                CancellationToken.None);
            if (processed == 0)
            {
                break;
            }
        }
    }

    private static async Task<Price> WaitForStripePriceAsync(
        StripeClient stripeClient,
        string priceId,
        bool expectedActive,
        TimeSpan timeout)
    {
        var deadline = DateTimeOffset.UtcNow.Add(timeout);
        var priceService = new PriceService(stripeClient);
        Price? last = null;

        while (DateTimeOffset.UtcNow <= deadline)
        {
            last = await priceService.GetAsync(priceId);
            if (last.Active == expectedActive)
            {
                return last;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }

        return last ?? await priceService.GetAsync(priceId);
    }

    private Task CleanupAsync(Guid? planId, Guid? planPriceId, long? outboxMessageId)
    {
        var outboxMessageIds = outboxMessageId.HasValue
            ? new[] { outboxMessageId.Value }
            : Array.Empty<long>();

        return CleanupAsync(planId, planPriceId, outboxMessageIds);
    }

    private Task CleanupAsync(Guid? planId, Guid? planPriceId, IReadOnlyCollection<long> outboxMessageIds)
    {
        var planPriceIds = planPriceId.HasValue
            ? new[] { planPriceId.Value }
            : Array.Empty<Guid>();

        return CleanupAsync(planId, planPriceIds, outboxMessageIds);
    }

    private async Task CleanupAsync(
        Guid? planId,
        IReadOnlyCollection<Guid> planPriceIds,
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
