using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

/// <summary>
/// Outbox integration event published when a subscription reaches the end of its period and expires.
/// </summary>
/// <param name="SubscriptionId">The subscription id.</param>
/// <param name="UserId">The user id the subscription belonged to.</param>
/// <param name="PlanId">The plan id the subscription was for.</param>
/// <param name="Provider">The payment provider (for example stripe).</param>
/// <param name="ProviderSubscriptionId">The provider-specific subscription id.</param>
/// <param name="CurrentPeriodStartsOn">Start of the final billing period (UTC).</param>
/// <param name="CurrentPeriodEndsOn">End of the final billing period (UTC).</param>
/// <param name="OccurredOn">When the expiration was recorded (UTC).</param>
[OutboxEvent("billing.subscriptions.expired")]
public sealed record SubscriptionExpired(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    string Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
