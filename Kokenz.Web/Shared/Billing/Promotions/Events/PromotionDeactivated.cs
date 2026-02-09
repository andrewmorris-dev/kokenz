using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

/// <summary>
/// Outbox integration event published when a promotion is deactivated.
/// </summary>
/// <param name="PromotionId">The deactivated promotion id.</param>
/// <param name="PlanId">The plan id the promotion belongs to.</param>
/// <param name="OccurredOn">When the deactivation occurred (UTC).</param>
[OutboxEvent("billing.promotions.deactivated")]
public sealed record PromotionDeactivated(
    Guid PromotionId,
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
