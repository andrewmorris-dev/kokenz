using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

[OutboxEvent("billing.plans.trial-days-changed")]
public sealed record PlanTrialDaysChanged(
    Guid PlanId,
    int TrialDays,
    DateTimeOffset OccurredOn) : IOutboxEvent;
