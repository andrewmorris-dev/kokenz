using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Purchases.Events;

/// <summary>
/// Outbox integration event published when a completed purchase is later revoked.
/// </summary>
/// <param name="PurchaseId">The purchase id.</param>
/// <param name="RevokedOn">When the purchase was revoked (UTC).</param>
/// <param name="OccurredOn">When the event was recorded (UTC).</param>
[OutboxEvent("billing.purchases.revoked")]
public sealed record PurchaseRevoked(
    Guid PurchaseId,
    DateTimeOffset RevokedOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
