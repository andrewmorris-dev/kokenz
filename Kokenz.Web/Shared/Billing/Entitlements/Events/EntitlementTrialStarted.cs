using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Entitlements.Events;

[OutboxEvent("billing.entitlements.trial-started")]
public sealed record EntitlementTrialStarted(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    string Status,
    string SourceProvider,
    string? SourceId,
    DateTimeOffset EffectiveOn,
    DateTimeOffset? ExpiresOn,
    bool IsLifetime,
    DateTimeOffset OccurredOn) : IOutboxEvent;
