using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

/// <summary>
/// Outbox integration event published when a plan is deactivated.
/// </summary>
/// <param name="PlanId">The deactivated plan id.</param>
/// <param name="OccurredOn">When the deactivation occurred (UTC).</param>
[OutboxEvent("billing.plans.deactivated")]
public sealed record PlanDeactivated(
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
