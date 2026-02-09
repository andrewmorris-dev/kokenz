using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Entitlements.Events;

/// <summary>
/// Outbox integration event published when an entitlement is revoked.
/// </summary>
/// <param name="EntitlementId">The entitlement id.</param>
/// <param name="UserId">The user id the entitlement applied to.</param>
/// <param name="PlanId">The plan id the entitlement granted access to.</param>
/// <param name="Status">The entitlement status after revocation.</param>
/// <param name="SourceProvider">The provider that sourced the entitlement (for example none, stripe).</param>
/// <param name="SourceId">Optional provider-specific id for the source record (for example subscription id).</param>
/// <param name="EffectiveOn">When the entitlement became effective (UTC).</param>
/// <param name="ExpiresOn">When the entitlement expires (UTC), if applicable.</param>
/// <param name="IsLifetime">Whether the entitlement is lifetime (never expires).</param>
/// <param name="OccurredOn">When the revocation occurred (UTC).</param>
[OutboxEvent("billing.entitlements.revoked")]
public sealed record EntitlementRevoked(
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
