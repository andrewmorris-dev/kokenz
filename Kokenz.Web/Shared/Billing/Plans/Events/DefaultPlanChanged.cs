using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

[OutboxEvent("billing.plans.default-changed")]
public sealed record DefaultPlanChanged(
    Guid? PreviousPlanId,
    Guid NewPlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
