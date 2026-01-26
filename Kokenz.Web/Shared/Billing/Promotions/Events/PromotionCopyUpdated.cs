using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

[OutboxEvent("billing.promotions.copy-updated")]
public sealed record PromotionCopyUpdated(
    Guid PromotionId,
    Guid PlanId,
    string Label,
    string Note,
    DateTimeOffset OccurredOn) : IOutboxEvent;
