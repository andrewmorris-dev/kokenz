using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Subscriptions.Events;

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
