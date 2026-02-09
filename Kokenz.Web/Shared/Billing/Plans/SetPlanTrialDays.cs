namespace Kokenz.Web.Shared.Billing.Plans;

/// <summary>
/// Defines the shared request/response contract for updating a plan's trial days.
/// </summary>
public class SetPlanTrialDays
{
    /// <summary>
    /// Request to update trial days for a plan.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    /// <param name="TrialDays">The number of trial days to set.</param>
    public sealed record Request(Guid PlanId, int TrialDays);

    /// <summary>
    /// Result of a successful update.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    public sealed record Response(Guid PlanId);
}
