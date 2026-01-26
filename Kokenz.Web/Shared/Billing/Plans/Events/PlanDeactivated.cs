using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

[OutboxEvent("billing.plans.deactivated")]
public sealed record PlanDeactivated(
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
