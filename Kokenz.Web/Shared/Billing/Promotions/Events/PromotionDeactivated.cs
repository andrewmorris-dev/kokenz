using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

[OutboxEvent("billing.promotions.deactivated")]
public sealed record PromotionDeactivated(
    Guid PromotionId,
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
