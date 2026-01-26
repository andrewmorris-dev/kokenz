using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

[OutboxEvent("billing.promotions.activated")]
public sealed record PromotionActivated(
    Guid PromotionId,
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
