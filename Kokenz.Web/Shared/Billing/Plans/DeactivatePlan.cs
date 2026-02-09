namespace Kokenz.Web.Shared.Billing.Plans;

/// <summary>
/// Defines the shared request/response contract for deactivating a billing plan.
/// </summary>
public class DeactivatePlan
{
    /// <summary>
    /// Request to deactivate a plan.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    public sealed record Request(Guid PlanId);

    /// <summary>
    /// Result of a deactivate operation.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    /// <param name="IsActive">Whether the plan is active after the operation.</param>
    public sealed record Response(Guid PlanId, bool IsActive);
}
