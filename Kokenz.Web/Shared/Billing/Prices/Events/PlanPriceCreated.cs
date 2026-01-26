using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

[OutboxEvent("billing.plan-prices.created")]
public sealed record PlanPriceCreated(
    Guid PlanPriceId,
    Guid PlanId,
    string Interval,
    string Channel,
    string Currency,
    int AmountCents,
    string Provider,
    string? ProviderProductId,
    string? ProviderPriceId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
