using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

/// <summary>
/// Outbox integration event published when a plan is renamed.
/// </summary>
/// <param name="PlanId">The plan id.</param>
/// <param name="DisplayName">The new display name.</param>
/// <param name="OccurredOn">When the rename occurred (UTC).</param>
[OutboxEvent("billing.plans.renamed")]
public sealed record PlanRenamed(
    Guid PlanId,
    string DisplayName,
    DateTimeOffset OccurredOn) : IOutboxEvent;
