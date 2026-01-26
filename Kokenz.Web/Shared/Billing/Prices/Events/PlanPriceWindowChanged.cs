using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

[OutboxEvent("billing.plan-prices.window-changed")]
public sealed record PlanPriceWindowChanged(
    Guid PlanPriceId,
    Guid PlanId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
