namespace Kokenz.Web.Shared.Billing.Prices;

/// <summary>
/// Defines the shared request/response contract for activating a plan price.
/// </summary>
public class ActivatePlanPrice
{
    /// <summary>
    /// Request to activate a price.
    /// </summary>
    /// <param name="PlanPriceId">The plan price id.</param>
    public sealed record Request(Guid PlanPriceId);

    /// <summary>
    /// Result of an activate operation.
    /// </summary>
    /// <param name="PlanPriceId">The plan price id.</param>
    /// <param name="IsActive">Whether the plan price is active after the operation completes.</param>
    public sealed record Response(Guid PlanPriceId, bool IsActive);
}
