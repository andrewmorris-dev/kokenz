using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Entitlements.Events;

/// <summary>
/// Outbox integration event published when an entitlement expiration date changes.
/// </summary>
/// <param name="EntitlementId">The entitlement id.</param>
/// <param name="UserId">The user id the entitlement applies to.</param>
/// <param name="PlanId">The plan id the entitlement grants access to.</param>
/// <param name="Status">The entitlement status at the time of the change.</param>
/// <param name="ExpiresOn">The updated expiration date (UTC), if any.</param>
/// <param name="OccurredOn">When the expiration was updated (UTC).</param>
[OutboxEvent("billing.entitlements.expiration-changed")]
public sealed record EntitlementExpirationChanged(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    string Status,
    DateTimeOffset? ExpiresOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
