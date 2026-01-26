using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

[OutboxEvent("billing.subscriptions.plan-changed")]
public sealed record SubscriptionPlanChanged(
    Guid SubscriptionId,
    Guid UserId,
    Guid PreviousPlanId,
    Guid NewPlanId,
    string Provider,
    string ProviderSubscriptionId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
