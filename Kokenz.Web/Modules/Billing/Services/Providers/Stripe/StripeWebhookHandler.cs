using System.Text.Json;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Billing.Services.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Kokenz.Web.Modules.Billing.Services.Providers.Stripe;

/// <summary>
/// Stripe webhook handler that verifies signatures, deduplicates events, and applies subscription/customer updates.
/// </summary>
/// <remarks>
/// Webhook processing is designed to be idempotent. Events are stored as <see cref="ProviderEvent"/> records and
/// claimed via an atomic status update so multiple workers can receive the same Stripe event without double-applying
/// effects.
/// </remarks>
internal sealed class StripeWebhookHandler(
    IModuleDb db,
    StripeSignatureVerifier signatureVerifier,
    ILogger<StripeWebhookHandler> logger) : IPaymentProviderWebhookHandler
{
    private static readonly HashSet<string> SubscriptionEvents = new(StringComparer.OrdinalIgnoreCase)
    {
        "customer.subscription.created",
        "customer.subscription.updated",
        "customer.subscription.deleted"
    };

    private static readonly HashSet<string> CheckoutEvents = new(StringComparer.OrdinalIgnoreCase)
    {
        "checkout.session.completed"
    };

    public PaymentProvider Provider => PaymentProvider.Stripe;

    /// <summary>
    /// Processes a Stripe webhook request and returns a normalized result for the API receiver.
    /// </summary>
    public async Task<ProviderWebhookResult> HandleAsync(ProviderWebhookRequest request, CancellationToken cancellationToken)
    {
        if (request.Provider != PaymentProvider.Stripe)
        {
            return new ProviderWebhookResult(
                ProviderWebhookStatus.InvalidPayload,
                "Provider mismatch.");
        }

        request.Headers.TryGetValue("Stripe-Signature", out var signature);
        try
        {
            return await ProcessAsync(request.Payload, signature ?? string.Empty, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Stripe webhook failed before processing completed.");
            return new ProviderWebhookResult(ProviderWebhookStatus.Failed, ex.Message);
        }
    }

    private async Task<ProviderWebhookResult> ProcessAsync(string payload, string signature, CancellationToken cancellationToken)
    {
        var validation = signatureVerifier.Validate(payload, signature);
        if (!validation.IsValid)
        {
            return new ProviderWebhookResult(ProviderWebhookStatus.InvalidSignature, validation.Error);
        }

        StripeWebhookEvent stripeEvent;
        try
        {
            stripeEvent = ParseEvent(payload);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Stripe webhook payload could not be parsed.");
            return new ProviderWebhookResult(ProviderWebhookStatus.InvalidPayload, ex.Message);
        }

        var now = DateTimeOffset.UtcNow;
        var providerEvent = await db.ProviderEvents
            .SingleOrDefaultAsync(evt =>
                evt.Provider == PaymentProvider.Stripe &&
                evt.ProviderEventId == stripeEvent.Id,
                cancellationToken);

        if (providerEvent is null)
        {
            providerEvent = ProviderEvent.Receive(
                PaymentProvider.Stripe,
                stripeEvent.Id,
                stripeEvent.Type,
                payload,
                signature,
                now);

            db.ProviderEvents.Add(providerEvent);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                logger.LogWarning(ex, "Stripe event {EventId} was inserted by another worker.", stripeEvent.Id);
                providerEvent = await db.ProviderEvents
                    .SingleOrDefaultAsync(evt =>
                        evt.Provider == PaymentProvider.Stripe &&
                        evt.ProviderEventId == stripeEvent.Id,
                        cancellationToken);

                if (providerEvent is null)
                {
                    throw;
                }
            }
        }

        var claimed = await TryClaimEventAsync(providerEvent.Id, cancellationToken);
        if (!claimed)
        {
            return new ProviderWebhookResult(ProviderWebhookStatus.Duplicate);
        }

        providerEvent.MarkProcessing();

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var handled = await HandleEventAsync(stripeEvent, cancellationToken);
            if (!handled)
            {
                providerEvent.MarkIgnored(now, $"Unhandled event type '{stripeEvent.Type}'.");
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new ProviderWebhookResult(ProviderWebhookStatus.Ignored);
            }

            providerEvent.MarkProcessed(now);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new ProviderWebhookResult(ProviderWebhookStatus.Processed);
        }
        catch (Exception ex)
        {
            providerEvent.MarkFailed(now, ex.Message);
            await db.SaveChangesAsync(cancellationToken);
            logger.LogError(ex, "Stripe webhook processing failed for event {EventId}.", stripeEvent.Id);
            return new ProviderWebhookResult(ProviderWebhookStatus.Failed, ex.Message);
        }
    }

    private async Task<bool> HandleEventAsync(StripeWebhookEvent stripeEvent, CancellationToken cancellationToken)
    {
        if (SubscriptionEvents.Contains(stripeEvent.Type))
        {
            await HandleSubscriptionEventAsync(stripeEvent, cancellationToken);
            return true;
        }

        if (CheckoutEvents.Contains(stripeEvent.Type))
        {
            await HandleCheckoutSessionCompletedAsync(stripeEvent, cancellationToken);
            return true;
        }

        return false;
    }

    private async Task<bool> TryClaimEventAsync(Guid providerEventId, CancellationToken cancellationToken)
    {
        var rows = await db.ProviderEvents
            .Where(evt =>
                evt.Id == providerEventId &&
                (evt.Status == ProviderEventStatus.Received || evt.Status == ProviderEventStatus.Failed))
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(evt => evt.Status, ProviderEventStatus.Processing)
                .SetProperty(evt => evt.Error, (string?)null),
                cancellationToken);

        return rows > 0;
    }

    private async Task HandleSubscriptionEventAsync(StripeWebhookEvent stripeEvent, CancellationToken cancellationToken)
    {
        var subscription = stripeEvent.Data;

        var subscriptionId = GetRequiredString(subscription, "id");
        var customerId = GetRequiredString(subscription, "customer");
        var statusText = GetRequiredString(subscription, "status");
        var (periodStart, periodEnd) = GetSubscriptionPeriod(subscription);
        var canceledOn = GetOptionalUnixTime(subscription, "canceled_at");
        var priceId = GetSubscriptionPriceId(subscription);

        var customer = await db.ProviderCustomers
            .SingleOrDefaultAsync(
                candidate => candidate.Provider == PaymentProvider.Stripe && candidate.ProviderCustomerId == customerId,
                cancellationToken);
        if (customer is null)
        {
            throw new InvalidOperationException($"Stripe customer '{customerId}' is not mapped to a user.");
        }

        var planPrice = await db.PlanPrices
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(
                candidate => candidate.Provider == PaymentProvider.Stripe && candidate.ProviderPriceId == priceId,
                cancellationToken);
        if (planPrice is null)
        {
            throw new InvalidOperationException($"Stripe price '{priceId}' is not mapped to a billing plan price.");
        }

        var status = MapSubscriptionStatus(statusText);
        var canceledAt = status == SubscriptionStatus.Canceled ? canceledOn : null;

        var subscriptionEntity = await db.Subscriptions
            .SingleOrDefaultAsync(
                candidate => candidate.Provider == PaymentProvider.Stripe &&
                             candidate.ProviderSubscriptionId == subscriptionId,
                cancellationToken);

        if (subscriptionEntity is null)
        {
            subscriptionEntity = Subscription.Create(
                customer.UserId,
                planPrice.PlanId,
                PaymentProvider.Stripe,
                subscriptionId,
                status,
                periodStart,
                periodEnd,
                canceledAt);
            db.Subscriptions.Add(subscriptionEntity);
        }
        else
        {
            if (subscriptionEntity.PlanId != planPrice.PlanId)
            {
                subscriptionEntity.ChangePlan(planPrice.PlanId);
            }

            subscriptionEntity.UpdateStatus(status, canceledAt);
            subscriptionEntity.UpdatePeriod(periodStart, periodEnd);
        }

        await UpsertEntitlementAsync(
            subscriptionEntity,
            planPrice.PlanId,
            periodStart,
            periodEnd,
            status,
            cancellationToken);
    }

    private async Task HandleCheckoutSessionCompletedAsync(StripeWebhookEvent stripeEvent, CancellationToken cancellationToken)
    {
        var session = stripeEvent.Data;

        var customerId = GetRequiredString(session, "customer");
        var userId = ResolveUserId(session);

        var existing = await db.ProviderCustomers
            .SingleOrDefaultAsync(
                candidate => candidate.UserId == userId && candidate.Provider == PaymentProvider.Stripe,
                cancellationToken);

        if (existing is null)
        {
            db.ProviderCustomers.Add(ProviderCustomer.Create(userId, PaymentProvider.Stripe, customerId));
            return;
        }

        if (!string.Equals(existing.ProviderCustomerId, customerId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Stripe customer mismatch for user {userId:D}. Expected '{existing.ProviderCustomerId}', got '{customerId}'.");
        }
    }

    private async Task UpsertEntitlementAsync(
        Subscription subscription,
        Guid planId,
        DateTimeOffset periodStart,
        DateTimeOffset periodEnd,
        SubscriptionStatus status,
        CancellationToken cancellationToken)
    {
        var entitlement = await db.Entitlements
            .SingleOrDefaultAsync(
                candidate => candidate.SourceProvider == PaymentProvider.Stripe &&
                             candidate.SourceId == subscription.ProviderSubscriptionId,
                cancellationToken);

        if (entitlement is not null && entitlement.PlanId != planId)
        {
            entitlement.UpdateStatus(EntitlementStatus.Revoked, entitlement.ExpiresOn);
            entitlement = null;
        }

        var targetStatus = MapEntitlementStatus(status, periodEnd);
        var targetExpiresOn = periodEnd;

        if (entitlement is null)
        {
            entitlement = Entitlement.Create(
                subscription.UserId,
                planId,
                targetStatus,
                PaymentProvider.Stripe,
                subscription.ProviderSubscriptionId,
                periodStart,
                targetExpiresOn,
                isLifetime: false);
            db.Entitlements.Add(entitlement);
            return;
        }

        entitlement.UpdateStatus(targetStatus, targetExpiresOn);
    }

    private static SubscriptionStatus MapSubscriptionStatus(string status)
    {
        return status.ToLowerInvariant() switch
        {
            "trialing" => SubscriptionStatus.Trialing,
            "active" => SubscriptionStatus.Active,
            "past_due" => SubscriptionStatus.PastDue,
            "canceled" => SubscriptionStatus.Canceled,
            "unpaid" => SubscriptionStatus.PastDue,
            "incomplete" => SubscriptionStatus.PastDue,
            "incomplete_expired" => SubscriptionStatus.Expired,
            _ => SubscriptionStatus.Expired
        };
    }

    private static EntitlementStatus MapEntitlementStatus(SubscriptionStatus status, DateTimeOffset periodEnd)
    {
        var now = DateTimeOffset.UtcNow;

        return status switch
        {
            SubscriptionStatus.Trialing => EntitlementStatus.Trial,
            SubscriptionStatus.Active => EntitlementStatus.Active,
            SubscriptionStatus.PastDue => EntitlementStatus.Active,
            SubscriptionStatus.Canceled => periodEnd > now ? EntitlementStatus.Active : EntitlementStatus.Expired,
            SubscriptionStatus.Expired => EntitlementStatus.Expired,
            _ => EntitlementStatus.Expired
        };
    }

    private static StripeWebhookEvent ParseEvent(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        var root = document.RootElement;

        var id = GetRequiredString(root, "id");
        var type = GetRequiredString(root, "type");

        if (!root.TryGetProperty("data", out var data))
        {
            throw new InvalidOperationException("Stripe event payload is missing the data object.");
        }

        if (!data.TryGetProperty("object", out var dataObject))
        {
            throw new InvalidOperationException("Stripe event payload is missing the data.object payload.");
        }

        return new StripeWebhookEvent(id, type, dataObject.Clone());
    }

    private static string GetSubscriptionPriceId(JsonElement subscription)
    {
        if (!subscription.TryGetProperty("items", out var items) ||
            !items.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array ||
            data.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Stripe subscription is missing price data.");
        }

        var firstItem = data[0];
        if (!firstItem.TryGetProperty("price", out var price) ||
            !price.TryGetProperty("id", out var priceIdElement))
        {
            throw new InvalidOperationException("Stripe subscription is missing price id.");
        }

        var priceId = priceIdElement.GetString();
        if (string.IsNullOrWhiteSpace(priceId))
        {
            throw new InvalidOperationException("Stripe price id is empty.");
        }

        return priceId;
    }

    private static (DateTimeOffset PeriodStart, DateTimeOffset PeriodEnd) GetSubscriptionPeriod(JsonElement subscription)
    {
        var periodStart = GetOptionalUnixTime(subscription, "current_period_start");
        var periodEnd = GetOptionalUnixTime(subscription, "current_period_end");

        if (periodStart.HasValue && periodEnd.HasValue)
        {
            return (periodStart.Value, periodEnd.Value);
        }

        if (!subscription.TryGetProperty("items", out var items) ||
            !items.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Array ||
            data.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Stripe subscription is missing period data.");
        }

        var firstItem = data[0];
        periodStart ??= GetOptionalUnixTime(firstItem, "current_period_start");
        periodEnd ??= GetOptionalUnixTime(firstItem, "current_period_end");

        if (!periodStart.HasValue || !periodEnd.HasValue)
        {
            throw new InvalidOperationException("Stripe subscription is missing period data.");
        }

        return (periodStart.Value, periodEnd.Value);
    }

    private static string GetRequiredString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            throw new InvalidOperationException($"Stripe payload is missing '{name}'.");
        }

        var result = value.GetString();
        if (string.IsNullOrWhiteSpace(result))
        {
            throw new InvalidOperationException($"Stripe payload '{name}' is empty.");
        }

        return result;
    }

    private static string? GetOptionalString(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        var result = value.GetString();
        return string.IsNullOrWhiteSpace(result) ? null : result;
    }

    private static Guid ResolveUserId(JsonElement session)
    {
        var clientReference = GetOptionalString(session, "client_reference_id");
        if (!string.IsNullOrWhiteSpace(clientReference) && Guid.TryParse(clientReference, out var parsed))
        {
            return parsed;
        }

        var metadataUserId = GetMetadataValue(session, "user_id");
        if (!string.IsNullOrWhiteSpace(metadataUserId) && Guid.TryParse(metadataUserId, out parsed))
        {
            return parsed;
        }

        throw new InvalidOperationException("Stripe checkout session is missing a valid user id.");
    }

    private static string? GetMetadataValue(JsonElement element, string name)
    {
        if (!element.TryGetProperty("metadata", out var metadata) || metadata.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!metadata.TryGetProperty(name, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        return value.GetString();
    }

    private static DateTimeOffset GetRequiredUnixTime(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            throw new InvalidOperationException($"Stripe payload is missing '{name}'.");
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var seconds))
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }

        throw new InvalidOperationException($"Stripe payload '{name}' must be a unix timestamp.");
    }

    private static DateTimeOffset? GetOptionalUnixTime(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var seconds))
        {
            if (seconds <= 0)
            {
                return null;
            }

            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }

        return null;
    }

    private sealed record StripeWebhookEvent(string Id, string Type, JsonElement Data);
}
