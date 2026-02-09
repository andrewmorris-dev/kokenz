namespace Kokenz.Web.Shared.Billing.Prices;

/// <summary>
/// Defines the shared request/response contract for updating a plan price availability window.
/// </summary>
public class SetPlanPriceWindow
{
    /// <summary>
    /// Request to set the start/end window for when a price is offerable.
    /// </summary>
    /// <param name="PlanPriceId">The plan price id.</param>
    /// <param name="StartsOn">When the price becomes offerable (UTC). <c>null</c> means immediately.</param>
    /// <param name="EndsOn">When the price stops being offerable (UTC). <c>null</c> means no end date.</param>
    public sealed record Request(Guid PlanPriceId, DateTimeOffset? StartsOn, DateTimeOffset? EndsOn);

    /// <summary>
    /// Result of a successful update.
    /// </summary>
    /// <param name="PlanPriceId">The plan price id.</param>
    public sealed record Response(Guid PlanPriceId);
}
