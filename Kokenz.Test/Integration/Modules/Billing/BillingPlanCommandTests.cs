using System.Net;
using System.Net.Http.Json;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Shared.Billing.Plans;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SharedDefaultPlanChanged = Kokenz.Web.Shared.Billing.Plans.Events.DefaultPlanChanged;
using SharedPlanActivated = Kokenz.Web.Shared.Billing.Plans.Events.PlanActivated;
using SharedPlanCreated = Kokenz.Web.Shared.Billing.Plans.Events.PlanCreated;
using SharedPlanDeactivated = Kokenz.Web.Shared.Billing.Plans.Events.PlanDeactivated;
using SharedPlanRenamed = Kokenz.Web.Shared.Billing.Plans.Events.PlanRenamed;
using SharedPlanTrialDaysChanged = Kokenz.Web.Shared.Billing.Plans.Events.PlanTrialDaysChanged;

namespace Kokenz.Test.Integration.Modules.Billing;

[Collection("Seeder")]
public sealed class BillingPlanCommandTests
{
    private readonly TestFixture _fixture;

    public BillingPlanCommandTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanCreatesPlanAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        var key = $"plan-{Guid.NewGuid():N}";
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            var response = await client.PostAsJsonAsync(
                "/api/billing/plans",
                new CreatePlan.Request(key, "Plan Alpha", "subscription", 7, false));

            response.StatusCode.ShouldBe(HttpStatusCode.Created);
            var payload = await response.Content.ReadFromJsonAsync<CreatePlan.Response>();
            payload.ShouldNotBeNull();
            planId = payload!.PlanId;

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var plan = await db.Plans.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == planId);
            plan.Key.ShouldBe(key);
            plan.DisplayName.ShouldBe("Plan Alpha");
            plan.Type.ShouldBe(PlanType.Subscription);
            plan.TrialDays.ShouldBe(7);
            plan.IsDefault.ShouldBeFalse();

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                db,
                evt => evt.PlanId == planId);
            outbox.Event.ShouldNotBeNull();
            outbox.Event!.Key.ShouldBe(key);
            outbox.Event.DisplayName.ShouldBe("Plan Alpha");
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanDuplicateKeyReturnsConflict()
    {
        var client = _fixture.CreateAdminClient();
        var key = $"plan-{Guid.NewGuid():N}";
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            var firstResponse = await client.PostAsJsonAsync(
                "/api/billing/plans",
                new CreatePlan.Request(key, "Plan Alpha", "subscription", 7, false));

            firstResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
            var firstPayload = await firstResponse.Content.ReadFromJsonAsync<CreatePlan.Response>();
            firstPayload.ShouldNotBeNull();
            planId = firstPayload!.PlanId;

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanCreated>(
                    db,
                    evt => evt.PlanId == planId);
                outboxMessageId = outbox.MessageId;
            }

            var secondResponse = await client.PostAsJsonAsync(
                "/api/billing/plans",
                new CreatePlan.Request(key, "Plan Beta", "subscription", 7, false));

            secondResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanInvalidTypeReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsJsonAsync(
            "/api/billing/plans",
            new CreatePlan.Request($"plan-{Guid.NewGuid():N}", "Plan Alpha", "invalid-type", 7, false));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task CreatePlanOneTimeWithTrialDaysReturnsBadRequest()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsJsonAsync(
            "/api/billing/plans",
            new CreatePlan.Request($"plan-{Guid.NewGuid():N}", "Lifetime", "oneTime", 7, false));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task RenamePlanUpdatesPlanAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/rename",
                new RenamePlan.Request(planId.Value, "Plan Beta"));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var plan = await db.Plans.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == planId);
            plan.DisplayName.ShouldBe("Plan Beta");

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanRenamed>(
                db,
                evt => evt.PlanId == planId);
            outbox.Event.ShouldNotBeNull();
            outbox.Event!.DisplayName.ShouldBe("Plan Beta");
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task RenamePlanNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsJsonAsync(
            $"/api/billing/plans/{Guid.NewGuid():D}/rename",
            new RenamePlan.Request(Guid.NewGuid(), "Plan Beta"));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetPlanTrialDaysUpdatesPlanAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);

            var response = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/trial-days",
                new SetPlanTrialDays.Request(planId.Value, 14));

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var plan = await db.Plans.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == planId);
            plan.TrialDays.ShouldBe(14);

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanTrialDaysChanged>(
                db,
                evt => evt.PlanId == planId && evt.TrialDays == 14);
            outbox.Event.ShouldNotBeNull();
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetPlanTrialDaysNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsJsonAsync(
            $"/api/billing/plans/{Guid.NewGuid():D}/trial-days",
            new SetPlanTrialDays.Request(Guid.NewGuid(), 7));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetPlanTrialDaysForOneTimeReturnsBadRequest()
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

            var trialResponse = await client.PostAsJsonAsync(
                $"/api/billing/plans/{planId:D}/trial-days",
                new SetPlanTrialDays.Request(planId.Value, 7));

            trialResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetDefaultPlanUpdatesDefaultsAndEmitsEvent()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        IReadOnlyCollection<Guid> originalDefaults;
        Guid? expectedPreviousDefaultId = null;
        long? outboxMessageId = null;

        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            originalDefaults = await db.Plans.IgnoreQueryFilters()
                .Where(plan => plan.IsDefault)
                .Select(plan => plan.Id)
                .ToListAsync();
            expectedPreviousDefaultId = originalDefaults.Count > 0
                ? originalDefaults.First()
                : null;
        }

        try
        {
            planId = await CreatePlanAsync(client);

            var response = await client.PostAsync(
                $"/api/billing/plans/{planId:D}/default",
                null);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var plan = await db.Plans.AsNoTracking()
                .SingleAsync(candidate => candidate.Id == planId);
            plan.IsDefault.ShouldBeTrue();

            if (originalDefaults.Count > 0)
            {
                var previousDefaults = await db.Plans.AsNoTracking()
                    .Where(candidate => originalDefaults.Contains(candidate.Id))
                    .ToListAsync();
                previousDefaults.ShouldAllBe(candidate => candidate.IsDefault == false);
            }

            var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedDefaultPlanChanged>(
                db,
                evt => evt.NewPlanId == planId && evt.PreviousPlanId == expectedPreviousDefaultId);
            outbox.Event.ShouldNotBeNull();
            outboxMessageId = outbox.MessageId;
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageId, originalDefaults);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetDefaultPlanNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsync(
            $"/api/billing/plans/{Guid.NewGuid():D}/default",
            null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task SetDefaultPlanInactiveReturnsConflict()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        long? outboxMessageId = null;

        try
        {
            planId = await CreatePlanAsync(client);

            var deactivateResponse = await client.PostAsync(
                $"/api/billing/plans/{planId:D}/deactivate",
                null);
            deactivateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanDeactivated>(
                    db,
                    evt => evt.PlanId == planId);
                outboxMessageId = outbox.MessageId;
            }

            var response = await client.PostAsync(
                $"/api/billing/plans/{planId:D}/default",
                null);

            response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task DeactivateDefaultPlanReturnsConflict()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        IReadOnlyCollection<Guid> originalDefaults;
        long? outboxMessageId = null;

        using (var scope = _fixture.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            originalDefaults = await db.Plans.IgnoreQueryFilters()
                .Where(plan => plan.IsDefault)
                .Select(plan => plan.Id)
                .ToListAsync();
        }

        try
        {
            planId = await CreatePlanAsync(client);

            var defaultResponse = await client.PostAsync(
                $"/api/billing/plans/{planId:D}/default",
                null);
            defaultResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedDefaultPlanChanged>(
                    db,
                    evt => evt.NewPlanId == planId);
                outboxMessageId = outbox.MessageId;
            }

            var deactivateResponse = await client.PostAsync(
                $"/api/billing/plans/{planId:D}/deactivate",
                null);
            deactivateResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageId, originalDefaults);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ActivateAndDeactivatePlanEmitEvents()
    {
        var client = _fixture.CreateAdminClient();
        Guid? planId = null;
        var outboxMessageIds = new List<long>();

        try
        {
            planId = await CreatePlanAsync(client);

            var deactivateResponse = await client.PostAsync(
                $"/api/billing/plans/{planId:D}/deactivate",
                null);
            deactivateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var plan = await db.Plans.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == planId);
                plan.InactivatedOn.ShouldNotBeNull();
                plan.IsDefault.ShouldBeFalse();

                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanDeactivated>(
                    db,
                    evt => evt.PlanId == planId);
                outbox.Event.ShouldNotBeNull();
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }

            var activateResponse = await client.PostAsync(
                $"/api/billing/plans/{planId:D}/activate",
                null);
            activateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var plan = await db.Plans.IgnoreQueryFilters()
                    .SingleAsync(candidate => candidate.Id == planId);
                plan.InactivatedOn.ShouldBeNull();

                var outbox = await BillingOutboxHelper.FindOutboxEventAsync<SharedPlanActivated>(
                    db,
                    evt => evt.PlanId == planId);
                outbox.Event.ShouldNotBeNull();
                if (outbox.MessageId.HasValue)
                {
                    outboxMessageIds.Add(outbox.MessageId.Value);
                }
            }
        }
        finally
        {
            await CleanupAsync(planId, outboxMessageIds);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task ActivatePlanNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsync(
            $"/api/billing/plans/{Guid.NewGuid():D}/activate",
            null);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task DeactivatePlanNotFoundReturnsNotFound()
    {
        var client = _fixture.CreateAdminClient();

        var response = await client.PostAsync(
            $"/api/billing/plans/{Guid.NewGuid():D}/deactivate",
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

    private Task CleanupAsync(Guid? planId, long? outboxMessageId, IReadOnlyCollection<Guid>? originalDefaults = null)
    {
        var outboxMessageIds = outboxMessageId.HasValue
            ? new[] { outboxMessageId.Value }
            : Array.Empty<long>();

        return CleanupAsync(planId, outboxMessageIds, originalDefaults);
    }

    private async Task CleanupAsync(Guid? planId, IReadOnlyCollection<long> outboxMessageIds, IReadOnlyCollection<Guid>? originalDefaults = null)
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

        if (planId.HasValue)
        {
            var plan = await db.Plans.IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == planId.Value);
            if (plan is not null)
            {
                db.Plans.Remove(plan);
            }
        }

        if (originalDefaults is not null)
        {
            await using var transaction = await db.Database.BeginTransactionAsync();
            var currentDefaults = await db.Plans.IgnoreQueryFilters()
                .Where(plan => plan.IsDefault)
                .ToListAsync();
            foreach (var plan in currentDefaults)
            {
                plan.MarkDefault(false);
            }

            if (currentDefaults.Count > 0)
            {
                await db.SaveChangesAsync();
            }

            if (originalDefaults.Count > 0)
            {
                var restoreDefaults = await db.Plans.IgnoreQueryFilters()
                    .Where(plan => originalDefaults.Contains(plan.Id))
                    .ToListAsync();
                foreach (var plan in restoreDefaults)
                {
                    plan.MarkDefault(true);
                }
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return;
        }

        await db.SaveChangesAsync();
    }
}

