using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

/// <summary>
/// Outbox integration event published when a plan's trial days change.
/// </summary>
/// <param name="PlanId">The plan id.</param>
/// <param name="TrialDays">The updated number of trial days.</param>
/// <param name="OccurredOn">When the change occurred (UTC).</param>
[OutboxEvent("billing.plans.trial-days-changed")]
public sealed record PlanTrialDaysChanged(
    Guid PlanId,
    int TrialDays,
    DateTimeOffset OccurredOn) : IOutboxEvent;
