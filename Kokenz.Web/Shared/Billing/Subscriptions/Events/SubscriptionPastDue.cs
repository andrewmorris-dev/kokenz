using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

/// <summary>
/// Outbox integration event published when a subscription enters a past-due state.
/// </summary>
/// <param name="SubscriptionId">The subscription id.</param>
/// <param name="UserId">The user id the subscription belongs to.</param>
/// <param name="PlanId">The plan id the subscription is for.</param>
/// <param name="Provider">The payment provider (for example stripe).</param>
/// <param name="ProviderSubscriptionId">The provider-specific subscription id.</param>
/// <param name="CurrentPeriodStartsOn">Start of the current billing period (UTC).</param>
/// <param name="CurrentPeriodEndsOn">End of the current billing period (UTC).</param>
/// <param name="OccurredOn">When the past-due status was recorded (UTC).</param>
[OutboxEvent("billing.subscriptions.past-due")]
public sealed record SubscriptionPastDue(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    string Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
