using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

/// <summary>
/// Outbox integration event published when a promotion's display text changes.
/// </summary>
/// <param name="PromotionId">The promotion id.</param>
/// <param name="PlanId">The plan id the promotion belongs to.</param>
/// <param name="Label">The updated promotion label/headline.</param>
/// <param name="Note">The updated promotion descriptive note.</param>
/// <param name="OccurredOn">When the promotion text was updated (UTC).</param>
[OutboxEvent("billing.promotions.copy-updated")]
public sealed record PromotionCopyUpdated(
    Guid PromotionId,
    Guid PlanId,
    string Label,
    string Note,
    DateTimeOffset OccurredOn) : IOutboxEvent;
