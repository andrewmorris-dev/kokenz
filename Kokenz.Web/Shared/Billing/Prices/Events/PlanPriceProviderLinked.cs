using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

[OutboxEvent("billing.plan-prices.provider-linked")]
public sealed record PlanPriceProviderLinked(
    Guid PlanPriceId,
    Guid PlanId,
    string Provider,
    string? ProviderProductId,
    string? ProviderPriceId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
