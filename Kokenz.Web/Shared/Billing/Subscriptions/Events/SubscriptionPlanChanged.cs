using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

/// <summary>
/// Outbox integration event published when a subscription changes from one plan to another.
/// </summary>
/// <param name="SubscriptionId">The subscription id.</param>
/// <param name="UserId">The user id the subscription belongs to.</param>
/// <param name="PreviousPlanId">The previous plan id.</param>
/// <param name="NewPlanId">The new plan id.</param>
/// <param name="Provider">The payment provider (for example stripe).</param>
/// <param name="ProviderSubscriptionId">The provider-specific subscription id.</param>
/// <param name="OccurredOn">When the plan change was recorded (UTC).</param>
[OutboxEvent("billing.subscriptions.plan-changed")]
public sealed record SubscriptionPlanChanged(
    Guid SubscriptionId,
    Guid UserId,
    Guid PreviousPlanId,
    Guid NewPlanId,
    string Provider,
    string ProviderSubscriptionId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
