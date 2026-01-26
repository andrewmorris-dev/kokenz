using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

[OutboxEvent("billing.subscriptions.trial-started")]
public sealed record SubscriptionTrialStarted(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    string Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
