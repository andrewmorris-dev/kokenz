using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

/// <summary>
/// Outbox integration event published when a promotion is activated.
/// </summary>
/// <param name="PromotionId">The activated promotion id.</param>
/// <param name="PlanId">The plan id the promotion belongs to.</param>
/// <param name="OccurredOn">When the activation occurred (UTC).</param>
[OutboxEvent("billing.promotions.activated")]
public sealed record PromotionActivated(
    Guid PromotionId,
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
