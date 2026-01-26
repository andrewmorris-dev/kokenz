using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

[OutboxEvent("billing.plan-prices.activated")]
public sealed record PlanPriceActivated(
    Guid PlanPriceId,
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
