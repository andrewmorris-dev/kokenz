using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

/// <summary>
/// Outbox integration event published when a subscription is canceled.
/// </summary>
/// <param name="SubscriptionId">The subscription id.</param>
/// <param name="UserId">The user id the subscription belongs to.</param>
/// <param name="PlanId">The plan id the subscription is for.</param>
/// <param name="Provider">The payment provider (for example stripe).</param>
/// <param name="ProviderSubscriptionId">The provider-specific subscription id.</param>
/// <param name="CurrentPeriodStartsOn">Start of the current billing period (UTC).</param>
/// <param name="CurrentPeriodEndsOn">End of the current billing period (UTC).</param>
/// <param name="CanceledOn">When the subscription was canceled (UTC), if known.</param>
/// <param name="OccurredOn">When the cancelation was recorded (UTC).</param>
[OutboxEvent("billing.subscriptions.canceled")]
public sealed record SubscriptionCanceled(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    string Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn,
    DateTimeOffset? CanceledOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
