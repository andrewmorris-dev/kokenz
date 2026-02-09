using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

/// <summary>
/// Outbox integration event published when a plan price is deactivated.
/// </summary>
/// <param name="PlanPriceId">The deactivated plan price id.</param>
/// <param name="PlanId">The plan id the price belongs to.</param>
/// <param name="OccurredOn">When the deactivation occurred (UTC).</param>
[OutboxEvent("billing.plan-prices.deactivated")]
public sealed record PlanPriceDeactivated(
    Guid PlanPriceId,
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
