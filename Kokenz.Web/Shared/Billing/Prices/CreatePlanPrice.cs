namespace Kokenz.Web.Shared.Billing.Prices;

/// <summary>
/// Defines the shared request/response contract for creating a plan price.
/// </summary>
public class CreatePlanPrice
{
    /// <summary>
    /// Request to create a price offer for an existing plan.
    /// </summary>
    /// <param name="PlanId">The plan id the price belongs to.</param>
    /// <param name="Interval">The billing interval (for example monthly, annual, one-time, free).</param>
    /// <param name="Channel">The channel the price is offered in (for example web).</param>
    /// <param name="Currency">The ISO currency code (for example USD).</param>
    /// <param name="AmountCents">The amount in the smallest currency unit (for example cents).</param>
    /// <param name="Provider">The payment provider backing the offer (for example stripe). Use <c>none</c> for free offers.</param>
    /// <param name="ProviderProductId">Optional provider product id, if already known.</param>
    /// <param name="ProviderPriceId">Optional provider price id, if already known.</param>
    /// <param name="StartsOn">Optional time when the offer becomes available (UTC).</param>
    /// <param name="EndsOn">Optional time when the offer stops being available (UTC).</param>
    public sealed record Request(
        Guid PlanId,
        string Interval,
        string Channel,
        string Currency,
        int AmountCents,
        string Provider,
        string? ProviderProductId,
        string? ProviderPriceId,
        DateTimeOffset? StartsOn,
        DateTimeOffset? EndsOn);

    /// <summary>
    /// Result of a successful create operation.
    /// </summary>
    /// <param name="PlanPriceId">The created plan price id.</param>
    public sealed record Response(Guid PlanPriceId);
}
