using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Purchases.Events;

[OutboxEvent("billing.purchases.revoked")]
public sealed record PurchaseRevoked(
    Guid PurchaseId,
    DateTimeOffset RevokedOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
