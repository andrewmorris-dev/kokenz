using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

/// <summary>
/// Outbox integration event published when a plan price is activated.
/// </summary>
/// <param name="PlanPriceId">The activated plan price id.</param>
/// <param name="PlanId">The plan id the price belongs to.</param>
/// <param name="OccurredOn">When the activation occurred (UTC).</param>
[OutboxEvent("billing.plan-prices.activated")]
public sealed record PlanPriceActivated(
    Guid PlanPriceId,
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
