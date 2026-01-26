using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

[OutboxEvent("billing.plans.renamed")]
public sealed record PlanRenamed(
    Guid PlanId,
    string DisplayName,
    DateTimeOffset OccurredOn) : IOutboxEvent;
