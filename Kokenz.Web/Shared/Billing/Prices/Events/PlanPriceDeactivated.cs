using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

[OutboxEvent("billing.plan-prices.deactivated")]
public sealed record PlanPriceDeactivated(
    Guid PlanPriceId,
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
