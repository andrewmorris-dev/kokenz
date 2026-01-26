using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

[OutboxEvent("billing.subscriptions.activated")]
public sealed record SubscriptionActivated(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    string Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
