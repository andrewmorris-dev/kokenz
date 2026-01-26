using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Purchases.Events;

[OutboxEvent("billing.purchases.completed")]
public sealed record PurchaseCompleted(
    Guid PurchaseId,
    Guid UserId,
    Guid PlanId,
    string Provider,
    string ProviderPurchaseId,
    DateTimeOffset PurchasedOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
