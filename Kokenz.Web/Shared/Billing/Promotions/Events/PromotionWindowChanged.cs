using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

/// <summary>
/// Outbox integration event published when a promotion availability window changes.
/// </summary>
/// <param name="PromotionId">The promotion id.</param>
/// <param name="PlanId">The plan id the promotion belongs to.</param>
/// <param name="StartsOn">When the promotion becomes active (UTC).</param>
/// <param name="EndsOn">When the promotion stops being active (UTC).</param>
/// <param name="OccurredOn">When the window was updated (UTC).</param>
[OutboxEvent("billing.promotions.window-changed")]
public sealed record PromotionWindowChanged(
    Guid PromotionId,
    Guid PlanId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
