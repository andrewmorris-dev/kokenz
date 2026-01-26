using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

[OutboxEvent("billing.plans.activated")]
public sealed record PlanActivated(
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
