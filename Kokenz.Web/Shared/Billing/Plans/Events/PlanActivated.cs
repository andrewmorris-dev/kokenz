using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

/// <summary>
/// Outbox integration event published when a plan is activated.
/// </summary>
/// <param name="PlanId">The activated plan id.</param>
/// <param name="OccurredOn">When the activation occurred (UTC).</param>
[OutboxEvent("billing.plans.activated")]
public sealed record PlanActivated(
    Guid PlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
