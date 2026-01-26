using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

[OutboxEvent("billing.promotions.created")]
public sealed record PromotionCreated(
    Guid PromotionId,
    Guid PlanId,
    string Channel,
    string Label,
    string Note,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
