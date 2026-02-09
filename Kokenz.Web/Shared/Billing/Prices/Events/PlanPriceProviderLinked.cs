using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Prices.Events;

/// <summary>
/// Outbox integration event published when provider identifiers are linked to a plan price.
/// </summary>
/// <param name="PlanPriceId">The plan price id.</param>
/// <param name="PlanId">The plan id the price belongs to.</param>
/// <param name="Provider">The payment provider.</param>
/// <param name="ProviderProductId">The provider product id.</param>
/// <param name="ProviderPriceId">The provider price id when applicable.</param>
/// <param name="OccurredOn">When the provider ids were updated (UTC).</param>
[OutboxEvent("billing.plan-prices.provider-linked")]
public sealed record PlanPriceProviderLinked(
    Guid PlanPriceId,
    Guid PlanId,
    string Provider,
    string? ProviderProductId,
    string? ProviderPriceId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
