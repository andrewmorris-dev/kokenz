using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Entitlements.Events;

/// <summary>
/// Outbox integration event published when an entitlement enters a trial state.
/// </summary>
/// <param name="EntitlementId">The entitlement id.</param>
/// <param name="UserId">The user id the entitlement applies to.</param>
/// <param name="PlanId">The plan id the entitlement grants access to.</param>
/// <param name="Status">The entitlement status after the trial starts.</param>
/// <param name="SourceProvider">The provider that sourced the entitlement (for example none, stripe).</param>
/// <param name="SourceId">Optional provider-specific id for the source record (for example subscription id).</param>
/// <param name="EffectiveOn">When the trial becomes effective (UTC).</param>
/// <param name="ExpiresOn">When the trial expires (UTC), if applicable.</param>
/// <param name="IsLifetime">Whether the entitlement is lifetime (never expires).</param>
/// <param name="OccurredOn">When the trial started (UTC).</param>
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
