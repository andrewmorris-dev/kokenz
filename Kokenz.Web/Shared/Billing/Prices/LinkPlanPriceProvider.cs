namespace Kokenz.Web.Shared.Billing.Prices;

/// <summary>
/// Defines the shared request/response contract for linking a plan price to provider identifiers.
/// </summary>
public class LinkPlanPriceProvider
{
    /// <summary>
    /// Request to attach provider identifiers to an existing plan price.
    /// </summary>
    /// <param name="PlanPriceId">The plan price id.</param>
    /// <param name="ProviderProductId">The provider product id associated with the plan.</param>
    /// <param name="ProviderPriceId">The provider price id associated with the plan price, when applicable.</param>
    public sealed record Request(Guid PlanPriceId, string ProviderProductId, string? ProviderPriceId);

    /// <summary>
    /// Result of a successful link operation.
    /// </summary>
    /// <param name="PlanPriceId">The plan price id.</param>
    public sealed record Response(Guid PlanPriceId);
}
