using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Plans.Events;

/// <summary>
/// Outbox integration event published when a plan is created.
/// </summary>
/// <param name="PlanId">The created plan id.</param>
/// <param name="Key">The plan key.</param>
/// <param name="DisplayName">The plan display name.</param>
/// <param name="Type">The plan type.</param>
/// <param name="TrialDays">The configured trial days.</param>
/// <param name="IsDefault">Whether the plan is marked as default.</param>
/// <param name="OccurredOn">When the plan was created (UTC).</param>
[OutboxEvent("billing.plans.created")]
public sealed record PlanCreated(
    Guid PlanId,
    string Key,
    string DisplayName,
    string Type,
    int TrialDays,
    bool IsDefault,
    DateTimeOffset OccurredOn) : IOutboxEvent;
