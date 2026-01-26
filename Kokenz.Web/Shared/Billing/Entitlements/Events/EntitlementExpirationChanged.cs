using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Entitlements.Events;

[OutboxEvent("billing.entitlements.expiration-changed")]
public sealed record EntitlementExpirationChanged(
    Guid EntitlementId,
    Guid UserId,
    Guid PlanId,
    string Status,
    DateTimeOffset? ExpiresOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
