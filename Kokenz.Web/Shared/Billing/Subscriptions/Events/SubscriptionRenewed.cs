using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

/// <summary>
/// Outbox integration event published when a subscription renews into a new billing period.
/// </summary>
/// <param name="SubscriptionId">The subscription id.</param>
/// <param name="UserId">The user id the subscription belongs to.</param>
/// <param name="PlanId">The plan id the subscription is for.</param>
/// <param name="Provider">The payment provider (for example stripe).</param>
/// <param name="ProviderSubscriptionId">The provider-specific subscription id.</param>
/// <param name="CurrentPeriodStartsOn">Start of the renewed billing period (UTC).</param>
/// <param name="CurrentPeriodEndsOn">End of the renewed billing period (UTC).</param>
/// <param name="OccurredOn">When the renewal was recorded (UTC).</param>
[OutboxEvent("billing.subscriptions.renewed")]
public sealed record SubscriptionRenewed(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    string Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
