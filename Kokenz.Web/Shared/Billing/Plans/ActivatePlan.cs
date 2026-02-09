namespace Kokenz.Web.Shared.Billing.Plans;

/// <summary>
/// Defines the shared request/response contract for activating a billing plan.
/// </summary>
public class ActivatePlan
{
    /// <summary>
    /// Request to activate a plan.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    public sealed record Request(Guid PlanId);

    /// <summary>
    /// Result of an activate operation.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    /// <param name="IsActive">Whether the plan is active after the operation.</param>
    public sealed record Response(Guid PlanId, bool IsActive);
}
