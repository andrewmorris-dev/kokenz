using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Purchases.Events;

/// <summary>
/// Outbox integration event published when a one-time purchase is completed.
/// </summary>
/// <param name="PurchaseId">The purchase id.</param>
/// <param name="UserId">The user id the purchase belongs to.</param>
/// <param name="PlanId">The plan id being purchased.</param>
/// <param name="Provider">The payment provider (for example stripe).</param>
/// <param name="ProviderPurchaseId">The provider-specific purchase id.</param>
/// <param name="PurchasedOn">When the purchase was completed at the provider (UTC).</param>
/// <param name="OccurredOn">When the event was recorded (UTC).</param>
[OutboxEvent("billing.purchases.completed")]
public sealed record PurchaseCompleted(
    Guid PurchaseId,
    Guid UserId,
    Guid PlanId,
    string Provider,
    string ProviderPurchaseId,
    DateTimeOffset PurchasedOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
