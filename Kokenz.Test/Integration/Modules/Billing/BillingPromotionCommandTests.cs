using System.Net;
using System.Net.Http.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Shared.Billing.Plans;
using Kokenz.Web.Shared.Billing.Promotions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SharedPlanCreated = Kokenz.Web.Shared.Billing.Plans.Events.PlanCreated;
using SharedPromotionActivated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionActivated;
using SharedPromotionCopyUpdated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionCopyUpdated;
using SharedPromotionCreated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionCreated;
using SharedPromotionDeactivated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionDeactivated;
using SharedPromotionWindowChanged = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionWindowChanged;

namespace Kokenz.Test.Integration.Modules.Billing;

[Collection("Seeder")]
public sealed class BillingPromotionCommandTests
{
    private readonly TestFixture _fixture;

    public BillingPromotionCommandTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePromotionCreatesPromotionAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? promotionId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/promotions",
                new CreatePromotion.Request(
                    planId.Value,
                    "web",
                    "Best Value",
                    "Save annually",
                    null,
                    null));

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var payload = await response.Content.ReadFromJsonAsync<CreatePromotion.Response>();
            payload.ShouldNotBeNull();
            promotionId = payload!.PromotionId;

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var promotion = await db.Promotions.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == promotionId);
            planId.ShouldNotBeNull();
            promotion.PlanId.ShouldBe(planId.Value);
            promotion.Channel.ShouldBe(PlanChannel.Web);
            promotion.Label.ShouldBe("Best Value");
            promotion.Note.ShouldBe("Save annually");

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPromotionCreated>(
                db,
                evt => evt.PromotionId == promotionId);
            outbox.Event.ShouldNotBeNull();
            planId.ShouldNotBeNull();
            outbox.Event!.PlanId.ShouldBe(planId.Value);
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, promotionId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePromotionMissingPlanReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsJsonAsync(
            $"/api/billing/plans/{Guid.NewGuid():D}/promotions",
            new CreatePromotion.Request(
                Guid.NewGuid(),
                "web",
                "Best Value",
                "Save annually",
                null,
                null));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePromotionInvalidChannelReturnsBadRequest()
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
                $"/api/billing/plans/{planId:D}/promotions",
                new CreatePromotion.Request(
                    planId.Value,
                    "mars",
                    "Best Value",
                    "Save annually",
                    null,
                    null));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePromotionInvalidWindowReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        long? outboxMessageId = null;
        var startsOn = TrimToSeconds(DateTimeOffset.UtcNow.AddDays(2));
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
                $"/api/billing/plans/{planId:D}/promotions",
                new CreatePromotion.Request(
                    planId.Value,
                    "web",
                    "Best Value",
                    "Save annually",
                    startsOn,
                    endsOn));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, null, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UpdatePromotionCopyUpdatesPromotionAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? promotionId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);
            promotionId = await CreatePromotionAsync(client, planId.Value);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/promotions/{promotionId:D}/copy",
                new UpdatePromotionCopy.Request(promotionId.Value, "New Label", "New Note"));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var promotion = await db.Promotions.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == promotionId);
            promotion.Label.ShouldBe("New Label");
            promotion.Note.ShouldBe("New Note");

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPromotionCopyUpdated>(
                db,
                evt => evt.PromotionId == promotionId && evt.Label == "New Label");
            outbox.Event.ShouldNotBeNull();
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, promotionId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UpdatePromotionCopyNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsJsonAsync(
            $"/api/billing/promotions/{Guid.NewGuid():D}/copy",
            new UpdatePromotionCopy.Request(Guid.NewGuid(), "New Label", "New Note"));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UpdatePromotionWindowUpdatesPromotionAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? promotionId = null;
        long? outboxMessageId = null;
        var startsOn = TrimToSeconds(DateTimeOffset.UtcNow.AddDays(1));
        var endsOn = startsOn.AddDays(5);

        try
        {
            planId = await CreatePlanAsync(client);
            promotionId = await CreatePromotionAsync(client, planId.Value);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/promotions/{promotionId:D}/window",
                new UpdatePromotionWindow.Request(promotionId.Value, startsOn, endsOn));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var promotion = await db.Promotions.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == promotionId);
            promotion.StartsOn.ShouldBe(startsOn);
            promotion.EndsOn.ShouldBe(endsOn);

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPromotionWindowChanged>(
                db,
                evt => evt.PromotionId == promotionId && evt.StartsOn == startsOn);
            outbox.Event.ShouldNotBeNull();
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, promotionId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UpdatePromotionWindowNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();
        var startsOn = TrimToSeconds(DateTimeOffset.UtcNow.AddDays(1));
        var endsOn = startsOn.AddDays(2);

        var response = await client.PostAsJsonAsync(
            $"/api/billing/promotions/{Guid.NewGuid():D}/window",
            new UpdatePromotionWindow.Request(Guid.NewGuid(), startsOn, endsOn));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task UpdatePromotionWindowInvalidRangeReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? promotionId = null;
        long? outboxMessageId = null;
        var startsOn = TrimToSeconds(DateTimeOffset.UtcNow.AddDays(5));
        var endsOn = startsOn.AddDays(-1);

        try
        {
            planId = await CreatePlanAsync(client);
            promotionId = await CreatePromotionAsync(client, planId.Value);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPromotionCreated>(
                    db,
                    evt => evt.PromotionId == promotionId);
                outboxMessageId = outbox.MessageId;
            }

            var response = await client.PostAsJsonAsync(
                $"/api/billing/promotions/{promotionId:D}/window",
                new UpdatePromotionWindow.Request(promotionId.Value, startsOn, endsOn));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, promotionId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ActivateAndDeactivatePromotionEmitEvents()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        Guid? promotionId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            planId = await CreatePlanAsync(client);
            promotionId = await CreatePromotionAsync(client, planId.Value);

            var deactivateResponse = await client.PostAsync(
                $"/api/billing/promotions/{promotionId:D}/deactivate",
                null);
            deactivateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var promotion = await db.Promotions.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == promotionId);
                promotion.InactivatedOn.ShouldNotBeNull();

                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPromotionDeactivated>(
                    db,
                    evt => evt.PromotionId == promotionId);
                outbox.Event.ShouldNotBeNull();
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }

            var activateResponse = await client.PostAsync(
                $"/api/billing/promotions/{promotionId:D}/activate",
                null);
            activateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var promotion = await db.Promotions.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == promotionId);
                promotion.InactivatedOn.ShouldBeNull();

                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPromotionActivated>(
                    db,
                    evt => evt.PromotionId == promotionId);
                outbox.Event.ShouldNotBeNull();
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(planId, promotionId, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ActivatePromotionNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsync(
            $"/api/billing/promotions/{Guid.NewGuid():D}/activate",
            null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task DeactivatePromotionNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsync(
            $"/api/billing/promotions/{Guid.NewGuid():D}/deactivate",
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

    private async Task<Guid> CreatePromotionAsync(HttpClient client, Guid planId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/billing/plans/{planId:D}/promotions",
            new CreatePromotion.Request(
                planId,
                "web",
                "Best Value",
                "Save annually",
                null,
                null));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var payload = await response.Content.ReadFromJsonAsync<CreatePromotion.Response>();
        payload.ShouldNotBeNull();
        return payload!.PromotionId;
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

    private Task CleanupAsync(Guid? planId, Guid? promotionId, long? outboxMessageId)
    {
        var outboxMessageIds = outboxMessageId.HasValue
            ? new[] { outboxMessageId.Value }
            : Array.Empty<long>();

        return CleanupAsync(planId, promotionId, outboxMessageIds);
    }

    private async Task CleanupAsync(Guid? planId, Guid? promotionId, IReadOnlyCollection<long> outboxMessageIds)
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
