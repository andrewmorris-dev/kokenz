using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

/// <summary>
/// Outbox integration event published when a plan price is created.
/// </summary>
/// <param name="PlanPriceId">The created plan price id.</param>
/// <param name="PlanId">The plan id the price belongs to.</param>
/// <param name="Interval">The price interval.</param>
/// <param name="Channel">The channel the price is offered in.</param>
/// <param name="Currency">The currency code (for example USD).</param>
/// <param name="AmountCents">The amount in the smallest currency unit.</param>
/// <param name="Provider">The payment provider backing the offer.</param>
/// <param name="ProviderProductId">The provider product id when available.</param>
/// <param name="ProviderPriceId">The provider price id when available.</param>
/// <param name="StartsOn">When the price becomes offerable (UTC).</param>
/// <param name="EndsOn">When the price stops being offerable (UTC).</param>
/// <param name="OccurredOn">When the price was created (UTC).</param>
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
