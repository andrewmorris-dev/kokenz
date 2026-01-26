using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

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
