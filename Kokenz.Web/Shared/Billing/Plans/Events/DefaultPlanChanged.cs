using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

/// <summary>
/// Outbox integration event published when the default plan changes.
/// </summary>
/// <param name="PreviousPlanId">The previous default plan id, when one existed.</param>
/// <param name="NewPlanId">The new default plan id.</param>
/// <param name="OccurredOn">When the change occurred (UTC).</param>
[OutboxEvent("billing.plans.default-changed")]
public sealed record DefaultPlanChanged(
    Guid? PreviousPlanId,
    Guid NewPlanId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
