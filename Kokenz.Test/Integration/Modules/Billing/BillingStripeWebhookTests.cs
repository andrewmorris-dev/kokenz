using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Kokenz.Test.Helpers;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Gateway.Data;
using Kokenz.Web.Shared.Billing.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kokenz.Test.Integration.Modules.Billing;

[Collection("Seeder")]
public sealed class BillingStripeWebhookTests
{
    private const string StripeSecret = "whsec_test";
    private readonly TestFixture _fixture;

    public BillingStripeWebhookTests(TestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookCreatesSubscriptionAndEntitlement()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync();

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                seed.CustomerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                seed.PriceId);

            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signature = BuildSignatureHeader(StripeSecret, timestamp, payload);

            using (var request = new HttpRequestMessage(HttpMethod.Post, "/api/billing/webhooks/stripe"))
            {
                request.Headers.Add("Stripe-Signature", signature);
                request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

                var response = await client.SendAsync(request);
                var responseBody = await response.Content.ReadAsStringAsync();
                response.StatusCode.ShouldBe(HttpStatusCode.OK, responseBody);

                var responsePayload = await response.Content.ReadFromJsonAsync<ProviderWebhook.Response>();
                responsePayload.ShouldNotBeNull();
                responsePayload!.Status.ShouldBe("processed");
            }

            using (var duplicateRequest = new HttpRequestMessage(HttpMethod.Post, "/api/billing/webhooks/stripe"))
            {
                duplicateRequest.Headers.Add("Stripe-Signature", signature);
                duplicateRequest.Content = new StringContent(payload, Encoding.UTF8, "application/json");

                var duplicateResponse = await client.SendAsync(duplicateRequest);
                var duplicateBody = await duplicateResponse.Content.ReadAsStringAsync();
                duplicateResponse.StatusCode.ShouldBe(HttpStatusCode.OK, duplicateBody);

                var duplicatePayload = await duplicateResponse.Content.ReadFromJsonAsync<ProviderWebhook.Response>();
                duplicatePayload.ShouldNotBeNull();
                duplicatePayload!.Status.ShouldBe("duplicate");
            }

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();

                var subscription = await db.Subscriptions.IgnoreQueryFilters()
                    .SingleAsync(candidate =>
                        candidate.Provider == PaymentProvider.Stripe &&
                        candidate.ProviderSubscriptionId == subscriptionId);

                subscription.UserId.ShouldBe(seed.UserId);
                subscription.PlanId.ShouldBe(seed.PlanId);
                subscription.Status.ShouldBe(SubscriptionStatus.Active);
                subscription.CurrentPeriodStartsOn.ShouldBe(periodStart);
                subscription.CurrentPeriodEndsOn.ShouldBe(periodEnd);
                subscription.CanceledOn.ShouldBeNull();

                var entitlement = await db.Entitlements.IgnoreQueryFilters()
                    .SingleAsync(candidate =>
                        candidate.SourceProvider == PaymentProvider.Stripe &&
                        candidate.SourceId == subscriptionId);

                entitlement.UserId.ShouldBe(seed.UserId);
                entitlement.PlanId.ShouldBe(seed.PlanId);
                entitlement.Status.ShouldBe(EntitlementStatus.Active);
                entitlement.EffectiveOn.ShouldBe(periodStart);
                entitlement.ExpiresOn.ShouldBe(periodEnd);
                entitlement.IsLifetime.ShouldBeFalse();

                var providerEvent = await db.ProviderEvents
                    .SingleAsync(candidate =>
                        candidate.Provider == PaymentProvider.Stripe &&
                        candidate.ProviderEventId == eventId);

                providerEvent.Status.ShouldBe(ProviderEventStatus.Processed);
                providerEvent.EventType.ShouldBe("customer.subscription.created");

                var eventCount = await db.ProviderEvents
                    .CountAsync(candidate =>
                        candidate.Provider == PaymentProvider.Stripe &&
                        candidate.ProviderEventId == eventId);
                eventCount.ShouldBe(1);
            }
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookUsesSubscriptionItemPeriodWhenRootMissing()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync();

            var payload = BuildSubscriptionPayloadWithItemPeriod(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                seed.CustomerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                seed.PriceId);

            await PostWebhookAsync(client, payload);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var subscription = await db.Subscriptions.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);

            subscription.UserId.ShouldBe(seed.UserId);
            subscription.PlanId.ShouldBe(seed.PlanId);
            subscription.Status.ShouldBe(SubscriptionStatus.Active);
            subscription.CurrentPeriodStartsOn.ShouldBe(periodStart);
            subscription.CurrentPeriodEndsOn.ShouldBe(periodEnd);

            var entitlement = await db.Entitlements.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.SourceProvider == PaymentProvider.Stripe &&
                    candidate.SourceId == subscriptionId);

            entitlement.UserId.ShouldBe(seed.UserId);
            entitlement.PlanId.ShouldBe(seed.PlanId);
            entitlement.Status.ShouldBe(EntitlementStatus.Active);
            entitlement.EffectiveOn.ShouldBe(periodStart);
            entitlement.ExpiresOn.ShouldBe(periodEnd);
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookCheckoutSessionCompletedCreatesProviderCustomer()
    {
        var client = _fixture.CreateClient();
        var eventId = $"evt_{Guid.NewGuid():N}";
        var sessionId = $"cs_{Guid.NewGuid():N}";
        var customerId = $"cus_{Guid.NewGuid():N}";
        var userId = Guid.NewGuid();
        var outboxStartId = await GetOutboxStartIdAsync();

        try
        {
            var payload = BuildCheckoutSessionPayload(eventId, sessionId, customerId, userId);
            var response = await SendWebhookAsync(client, payload);
            var responseBody = await response.Content.ReadAsStringAsync();
            response.StatusCode.ShouldBe(HttpStatusCode.OK, responseBody);

            var responsePayload = await response.Content.ReadFromJsonAsync<ProviderWebhook.Response>();
            responsePayload.ShouldNotBeNull();
            responsePayload!.Status.ShouldBe("processed");

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var customer = await db.ProviderCustomers
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderCustomerId == customerId);

            customer.UserId.ShouldBe(userId);

            var providerEvent = await db.ProviderEvents
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderEventId == eventId);

            providerEvent.Status.ShouldBe(ProviderEventStatus.Processed);
        }
        finally
        {
            await CleanupAsync(
                Array.Empty<Guid>(),
                Array.Empty<Guid>(),
                customerId,
                sessionId,
                new[] { eventId },
                outboxStartId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookPastDueMarksSubscriptionAndEntitlementActive()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync();

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.updated",
                subscriptionId,
                seed.CustomerId,
                "past_due",
                periodStart,
                periodEnd,
                canceledOn: null,
                seed.PriceId);

            await PostWebhookAsync(client, payload);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var subscription = await db.Subscriptions.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);

            subscription.Status.ShouldBe(SubscriptionStatus.PastDue);
            subscription.CurrentPeriodStartsOn.ShouldBe(periodStart);
            subscription.CurrentPeriodEndsOn.ShouldBe(periodEnd);

            var entitlement = await db.Entitlements.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.SourceProvider == PaymentProvider.Stripe &&
                    candidate.SourceId == subscriptionId);

            entitlement.Status.ShouldBe(EntitlementStatus.Active);
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookCanceledExpiresEntitlementWhenPeriodEnded()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var activeStart = now.AddDays(-31);
        var activeEnd = now.AddDays(1);
        var canceledStart = now.AddDays(-31);
        var canceledEnd = now.AddDays(-1);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var cancelEventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync();

            var activePayload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                seed.CustomerId,
                "active",
                activeStart,
                activeEnd,
                canceledOn: null,
                seed.PriceId);

            await PostWebhookAsync(client, activePayload);

            var canceledPayload = BuildSubscriptionPayload(
                cancelEventId,
                "customer.subscription.deleted",
                subscriptionId,
                seed.CustomerId,
                "canceled",
                canceledStart,
                canceledEnd,
                canceledOn: canceledEnd,
                seed.PriceId);

            await PostWebhookAsync(client, canceledPayload);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var subscription = await db.Subscriptions.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);

            subscription.Status.ShouldBe(SubscriptionStatus.Canceled);
            subscription.CurrentPeriodEndsOn.ShouldBe(canceledEnd);
            subscription.CanceledOn.ShouldBe(canceledEnd);

            var entitlement = await db.Entitlements.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.SourceProvider == PaymentProvider.Stripe &&
                    candidate.SourceId == subscriptionId);

            entitlement.Status.ShouldBe(EntitlementStatus.Expired);
            entitlement.ExpiresOn.ShouldBe(canceledEnd);
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId, cancelEventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookTrialingKeepsTrialEntitlement()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now;
        var periodEnd = now.AddDays(7);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync();

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                seed.CustomerId,
                "trialing",
                periodStart,
                periodEnd,
                canceledOn: null,
                seed.PriceId);

            await PostWebhookAsync(client, payload);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var subscription = await db.Subscriptions.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);

            subscription.Status.ShouldBe(SubscriptionStatus.Trialing);
            subscription.CurrentPeriodStartsOn.ShouldBe(periodStart);
            subscription.CurrentPeriodEndsOn.ShouldBe(periodEnd);

            var entitlement = await db.Entitlements.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.SourceProvider == PaymentProvider.Stripe &&
                    candidate.SourceId == subscriptionId);

            entitlement.Status.ShouldBe(EntitlementStatus.Trial);
            entitlement.EffectiveOn.ShouldBe(periodStart);
            entitlement.ExpiresOn.ShouldBe(periodEnd);
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookExpiredMarksEntitlementExpired()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-40);
        var periodEnd = now.AddDays(-10);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync();

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.updated",
                subscriptionId,
                seed.CustomerId,
                "incomplete_expired",
                periodStart,
                periodEnd,
                canceledOn: null,
                seed.PriceId);

            await PostWebhookAsync(client, payload);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var subscription = await db.Subscriptions.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);

            subscription.Status.ShouldBe(SubscriptionStatus.Expired);
            subscription.CurrentPeriodEndsOn.ShouldBe(periodEnd);

            var entitlement = await db.Entitlements.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.SourceProvider == PaymentProvider.Stripe &&
                    candidate.SourceId == subscriptionId);

            entitlement.Status.ShouldBe(EntitlementStatus.Expired);
            entitlement.ExpiresOn.ShouldBe(periodEnd);
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookInvalidSignatureReturnsBadRequest()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        var customerId = $"cus_{Guid.NewGuid():N}";
        var priceId = $"price_{Guid.NewGuid():N}";
        var outboxStartId = await GetOutboxStartIdAsync();

        try
        {
            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                customerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                priceId);

            var response = await SendWebhookAsync(client, payload, "t=1,v1=invalid");
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var providerEventCount = await db.ProviderEvents
                .CountAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderEventId == eventId);
            providerEventCount.ShouldBe(0);
        }
        finally
        {
            await CleanupAsync(
                Array.Empty<Guid>(),
                Array.Empty<Guid>(),
                customerId,
                subscriptionId,
                new[] { eventId },
                outboxStartId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookMalformedPayloadReturnsBadRequest()
    {
        var client = _fixture.CreateClient();
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        var customerId = $"cus_{Guid.NewGuid():N}";
        var outboxStartId = await GetOutboxStartIdAsync();
        var payload = $$"""
{
  "id": "{{eventId}}",
  "type": "customer.subscription.created",
  "data": {}
}
""";

        try
        {
            var response = await SendWebhookAsync(client, payload);
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var providerEventCount = await db.ProviderEvents
                .CountAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderEventId == eventId);
            providerEventCount.ShouldBe(0);
        }
        finally
        {
            await CleanupAsync(
                Array.Empty<Guid>(),
                Array.Empty<Guid>(),
                customerId,
                subscriptionId,
                new[] { eventId },
                outboxStartId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookUnsupportedEventIsIgnored()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        var customerId = $"cus_{Guid.NewGuid():N}";
        var priceId = $"price_{Guid.NewGuid():N}";
        var outboxStartId = await GetOutboxStartIdAsync();

        try
        {
            var payload = BuildSubscriptionPayload(
                eventId,
                "invoice.created",
                subscriptionId,
                customerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                priceId);

            var response = await SendWebhookAsync(client, payload);
            response.StatusCode.ShouldBe(HttpStatusCode.OK);

            var responsePayload = await response.Content.ReadFromJsonAsync<ProviderWebhook.Response>();
            responsePayload.ShouldNotBeNull();
            responsePayload!.Status.ShouldBe("ignored");

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var providerEvent = await db.ProviderEvents
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderEventId == eventId);

            providerEvent.Status.ShouldBe(ProviderEventStatus.Ignored);
            providerEvent.EventType.ShouldBe("invoice.created");
        }
        finally
        {
            await CleanupAsync(
                Array.Empty<Guid>(),
                Array.Empty<Guid>(),
                customerId,
                subscriptionId,
                new[] { eventId },
                outboxStartId);
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookUnmappedCustomerFails()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync(includeCustomer: false);

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                seed.CustomerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                seed.PriceId);

            var response = await SendWebhookAsync(client, payload);
            response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var providerEvent = await db.ProviderEvents
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderEventId == eventId);

            providerEvent.Status.ShouldBe(ProviderEventStatus.Failed);

            var hasSubscription = await db.Subscriptions.IgnoreQueryFilters()
                .AnyAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);
            hasSubscription.ShouldBeFalse();
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookUnmappedPriceFails()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync();
            var missingPriceId = $"price_{Guid.NewGuid():N}";

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                seed.CustomerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                missingPriceId);

            var response = await SendWebhookAsync(client, payload);
            response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var providerEvent = await db.ProviderEvents
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderEventId == eventId);

            providerEvent.Status.ShouldBe(ProviderEventStatus.Failed);

            var hasSubscription = await db.Subscriptions.IgnoreQueryFilters()
                .AnyAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);
            hasSubscription.ShouldBeFalse();
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookRetryAfterFailureProcessesEvent()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync(includeCustomer: false);

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                seed.CustomerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                seed.PriceId);

            var response = await SendWebhookAsync(client, payload);
            response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);

            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                db.ProviderCustomers.Add(ProviderCustomer.Create(seed.UserId, PaymentProvider.Stripe, seed.CustomerId));
                await db.SaveChangesAsync();
            }

            var retryResponse = await SendWebhookAsync(client, payload);
            retryResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

            var retryPayload = await retryResponse.Content.ReadFromJsonAsync<ProviderWebhook.Response>();
            retryPayload.ShouldNotBeNull();
            retryPayload!.Status.ShouldBe("processed");

            using var verifyScope = _fixture.Services.CreateScope();
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDb>();

            var providerEvent = await verifyDb.ProviderEvents
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderEventId == eventId);
            providerEvent.Status.ShouldBe(ProviderEventStatus.Processed);

            var subscription = await verifyDb.Subscriptions.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);
            subscription.Status.ShouldBe(SubscriptionStatus.Active);

            var entitlement = await verifyDb.Entitlements.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.SourceProvider == PaymentProvider.Stripe &&
                    candidate.SourceId == subscriptionId);
            entitlement.Status.ShouldBe(EntitlementStatus.Active);
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookPlanChangeRevokesOldEntitlement()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(29);
        var eventId = $"evt_{Guid.NewGuid():N}";
        var updateEventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;
        Guid upgradedPlanId = Guid.Empty;
        Guid upgradedPriceId = Guid.Empty;

        try
        {
            seed = await SeedStripeCatalogAsync();

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.created",
                subscriptionId,
                seed.CustomerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                seed.PriceId);

            await PostWebhookAsync(client, payload);

            var upgradedPriceExternalId = $"price_{Guid.NewGuid():N}";
            using (var scope = _fixture.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                var upgradedPlan = Plan.Create($"plan-{Guid.NewGuid():N}", "Upgrade Plan", PlanType.Subscription, 0, false);
                db.Plans.Add(upgradedPlan);
                upgradedPlanId = upgradedPlan.Id;

                var upgradedPrice = PlanPrice.Create(
                    upgradedPlan.Id,
                    PlanInterval.Monthly,
                    PlanChannel.Web,
                    "USD",
                    1899,
                    PaymentProvider.Stripe,
                    $"prod_{Guid.NewGuid():N}",
                    upgradedPriceExternalId,
                    null,
                    null);
                db.PlanPrices.Add(upgradedPrice);
                upgradedPriceId = upgradedPrice.Id;

                await db.SaveChangesAsync();
            }

            var updatePayload = BuildSubscriptionPayload(
                updateEventId,
                "customer.subscription.updated",
                subscriptionId,
                seed.CustomerId,
                "active",
                periodStart,
                periodEnd,
                canceledOn: null,
                upgradedPriceExternalId);

            await PostWebhookAsync(client, updatePayload);

            using var verifyScope = _fixture.Services.CreateScope();
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<AppDb>();

            var subscription = await verifyDb.Subscriptions.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);
            subscription.PlanId.ShouldBe(upgradedPlanId);

            var entitlements = await verifyDb.Entitlements.IgnoreQueryFilters()
                .Where(candidate =>
                    candidate.SourceProvider == PaymentProvider.Stripe &&
                    candidate.SourceId == subscriptionId)
                .ToListAsync();

            entitlements.Count.ShouldBe(2);
            entitlements.ShouldContain(candidate =>
                candidate.PlanId == seed.PlanId && candidate.Status == EntitlementStatus.Revoked);
            entitlements.ShouldContain(candidate =>
                candidate.PlanId == upgradedPlanId && candidate.Status == EntitlementStatus.Active);
        }
        finally
        {
            if (seed is not null)
            {
                var planIds = upgradedPlanId == Guid.Empty
                    ? new[] { seed.PlanId }
                    : new[] { seed.PlanId, upgradedPlanId };
                var priceIds = upgradedPriceId == Guid.Empty
                    ? new[] { seed.PlanPriceId }
                    : new[] { seed.PlanPriceId, upgradedPriceId };

                await CleanupAsync(
                    planIds,
                    priceIds,
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId, updateEventId },
                    seed.OutboxStartId);
            }
        }
    }

    [Fact]
    [Trait(TraitName.Category, TraitCategory.Integration)]
    public async Task StripeWebhookCanceledWithFutureEndKeepsEntitlementActive()
    {
        var client = _fixture.CreateClient();
        var now = TrimToSeconds(DateTimeOffset.UtcNow);
        var periodStart = now.AddDays(-1);
        var periodEnd = now.AddDays(10);
        var canceledOn = now;
        var eventId = $"evt_{Guid.NewGuid():N}";
        var subscriptionId = $"sub_{Guid.NewGuid():N}";
        StripeSeedData? seed = null;

        try
        {
            seed = await SeedStripeCatalogAsync();

            var payload = BuildSubscriptionPayload(
                eventId,
                "customer.subscription.deleted",
                subscriptionId,
                seed.CustomerId,
                "canceled",
                periodStart,
                periodEnd,
                canceledOn,
                seed.PriceId);

            await PostWebhookAsync(client, payload);

            using var scope = _fixture.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();

            var subscription = await db.Subscriptions.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.Provider == PaymentProvider.Stripe &&
                    candidate.ProviderSubscriptionId == subscriptionId);

            subscription.Status.ShouldBe(SubscriptionStatus.Canceled);
            subscription.CanceledOn.ShouldBe(canceledOn);

            var entitlement = await db.Entitlements.IgnoreQueryFilters()
                .SingleAsync(candidate =>
                    candidate.SourceProvider == PaymentProvider.Stripe &&
                    candidate.SourceId == subscriptionId);

            entitlement.Status.ShouldBe(EntitlementStatus.Active);
            entitlement.ExpiresOn.ShouldBe(periodEnd);
        }
        finally
        {
            if (seed is not null)
            {
                await CleanupAsync(
                    new[] { seed.PlanId },
                    new[] { seed.PlanPriceId },
                    seed.CustomerId,
                    subscriptionId,
                    new[] { eventId },
                    seed.OutboxStartId);
            }
        }
    }

    private async Task CleanupAsync(
        IReadOnlyCollection<Guid> planIds,
        IReadOnlyCollection<Guid> planPriceIds,
        string customerId,
        string subscriptionId,
        IReadOnlyCollection<string> eventIds,
        long outboxStartId)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();

        var outbox = await db.OutboxMessages
            .Where(message => message.Id > outboxStartId)
            .ToListAsync();
        db.OutboxMessages.RemoveRange(outbox);

        var entitlements = await db.Entitlements.IgnoreQueryFilters()
            .Where(entitlement =>
                entitlement.SourceProvider == PaymentProvider.Stripe &&
                entitlement.SourceId == subscriptionId)
            .ToListAsync();
        db.Entitlements.RemoveRange(entitlements);

        var subscriptions = await db.Subscriptions.IgnoreQueryFilters()
            .Where(subscription =>
                subscription.Provider == PaymentProvider.Stripe &&
                subscription.ProviderSubscriptionId == subscriptionId)
            .ToListAsync();
        db.Subscriptions.RemoveRange(subscriptions);

        if (eventIds.Count > 0)
        {
            var providerEvents = await db.ProviderEvents
                .Where(evt =>
                    evt.Provider == PaymentProvider.Stripe &&
                    eventIds.Contains(evt.ProviderEventId))
                .ToListAsync();
            db.ProviderEvents.RemoveRange(providerEvents);
        }

        var customers = await db.ProviderCustomers
            .Where(customer =>
                customer.Provider == PaymentProvider.Stripe &&
                customer.ProviderCustomerId == customerId)
            .ToListAsync();
        db.ProviderCustomers.RemoveRange(customers);

        if (planPriceIds.Count > 0)
        {
            var prices = await db.PlanPrices.IgnoreQueryFilters()
                .Where(price => planPriceIds.Contains(price.Id))
                .ToListAsync();
            db.PlanPrices.RemoveRange(prices);
        }

        if (planIds.Count > 0)
        {
            var plans = await db.Plans.IgnoreQueryFilters()
                .Where(candidate => planIds.Contains(candidate.Id))
                .ToListAsync();
            db.Plans.RemoveRange(plans);
        }

        await db.SaveChangesAsync();
    }

    private async Task<StripeSeedData> SeedStripeCatalogAsync(bool includeCustomer = true)
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        var outboxStartId = await db.OutboxMessages.Select(message => (long?)message.Id).MaxAsync() ?? 0;

        var plan = Plan.Create($"plan-{Guid.NewGuid():N}", "Stripe Plan", PlanType.Subscription, 0, false);
        db.Plans.Add(plan);

        var priceId = $"price_{Guid.NewGuid():N}";
        var productId = $"prod_{Guid.NewGuid():N}";

        var price = PlanPrice.Create(
            plan.Id,
            PlanInterval.Monthly,
            PlanChannel.Web,
            "USD",
            1299,
            PaymentProvider.Stripe,
            productId,
            priceId,
            null,
            null);
        db.PlanPrices.Add(price);

        var customerId = $"cus_{Guid.NewGuid():N}";
        var userId = Guid.NewGuid();
        if (includeCustomer)
        {
            var customer = ProviderCustomer.Create(userId, PaymentProvider.Stripe, customerId);
            db.ProviderCustomers.Add(customer);
        }

        await db.SaveChangesAsync();

        return new StripeSeedData(
            plan.Id,
            price.Id,
            userId,
            customerId,
            productId,
            priceId,
            outboxStartId);
    }

    private async Task PostWebhookAsync(HttpClient client, string payload)
    {
        var response = await SendWebhookAsync(client, payload);
        var responseBody = await response.Content.ReadAsStringAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK, responseBody);
    }

    private async Task<HttpResponseMessage> SendWebhookAsync(HttpClient client, string payload, string? signatureOverride = null)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signature = signatureOverride ?? BuildSignatureHeader(StripeSecret, timestamp, payload);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/billing/webhooks/stripe");
        request.Headers.Add("Stripe-Signature", signature);
        request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

        return await client.SendAsync(request);
    }

    private async Task<long> GetOutboxStartIdAsync()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
        return await db.OutboxMessages.Select(message => (long?)message.Id).MaxAsync() ?? 0;
    }

    private static string BuildSignatureHeader(string secret, long timestamp, string payload)
    {
        var signedPayload = $"{timestamp}.{payload}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload));
        var signature = Convert.ToHexString(hash).ToLowerInvariant();
        return $"t={timestamp},v1={signature}";
    }

    private static string BuildSubscriptionPayload(
        string eventId,
        string eventType,
        string subscriptionId,
        string customerId,
        string status,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        DateTimeOffset? canceledOn,
        string priceId)
    {
        var canceledValue = canceledOn.HasValue
            ? canceledOn.Value.ToUnixTimeSeconds().ToString()
            : "null";

        return $$"""
{
  "id": "{{eventId}}",
  "type": "{{eventType}}",
  "data": {
    "object": {
      "id": "{{subscriptionId}}",
      "customer": "{{customerId}}",
      "status": "{{status}}",
      "current_period_start": {{periodStart.ToUnixTimeSeconds()}},
      "current_period_end": {{periodEnd.ToUnixTimeSeconds()}},
      "canceled_at": {{canceledValue}},
      "items": {
        "data": [
          {
            "price": {
              "id": "{{priceId}}"
            }
          }
        ]
      }
    }
  }
}
""";
    }

    private static string BuildSubscriptionPayloadWithItemPeriod(
        string eventId,
        string eventType,
        string subscriptionId,
        string customerId,
        string status,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        DateTimeOffset? canceledOn,
        string priceId)
    {
        var canceledValue = canceledOn.HasValue
            ? canceledOn.Value.ToUnixTimeSeconds().ToString()
            : "null";

        return $$"""
{
  "id": "{{eventId}}",
  "type": "{{eventType}}",
  "data": {
    "object": {
      "id": "{{subscriptionId}}",
      "customer": "{{customerId}}",
      "status": "{{status}}",
      "canceled_at": {{canceledValue}},
      "items": {
        "data": [
          {
            "current_period_start": {{periodStart.ToUnixTimeSeconds()}},
            "current_period_end": {{periodEnd.ToUnixTimeSeconds()}},
            "price": {
              "id": "{{priceId}}"
            }
          }
        ]
      }
    }
  }
}
""";
    }

    private static string BuildCheckoutSessionPayload(
        string eventId,
        string sessionId,
        string customerId,
        Guid userId)
    {
        return $$"""
{
  "id": "{{eventId}}",
  "type": "checkout.session.completed",
  "data": {
    "object": {
      "id": "{{sessionId}}",
      "customer": "{{customerId}}",
      "client_reference_id": "{{userId:D}}",
      "metadata": {
        "user_id": "{{userId:D}}"
      }
    }
  }
}
""";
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

    private sealed record StripeSeedData(
        Guid PlanId,
        Guid PlanPriceId,
        Guid UserId,
        string CustomerId,
        string ProductId,
        string PriceId,
        long OutboxStartId);
}

