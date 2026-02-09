using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

/// <summary>
/// Outbox integration event published when a plan price availability window changes.
/// </summary>
/// <param name="PlanPriceId">The plan price id.</param>
/// <param name="PlanId">The plan id the price belongs to.</param>
/// <param name="StartsOn">When the price becomes offerable (UTC).</param>
/// <param name="EndsOn">When the price stops being offerable (UTC).</param>
/// <param name="OccurredOn">When the window was updated (UTC).</param>
[OutboxEvent("billing.plan-prices.window-changed")]
public sealed record PlanPriceWindowChanged(
    Guid PlanPriceId,
    Guid PlanId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
