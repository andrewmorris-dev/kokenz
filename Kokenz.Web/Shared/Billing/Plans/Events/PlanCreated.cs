using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

[OutboxEvent("billing.plans.created")]
public sealed record PlanCreated(
    Guid PlanId,
    string Key,
    string DisplayName,
    string Type,
    int TrialDays,
    bool IsDefault,
    DateTimeOffset OccurredOn) : IOutboxEvent;
