namespace Kokenz.Web.Shared.Billing.Plans;

/// <summary>
/// Defines the shared request/response contract for setting the default plan.
/// </summary>
public class SetDefaultPlan
{
    /// <summary>
    /// Request to mark a plan as default.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    public sealed record Request(Guid PlanId);

    /// <summary>
    /// Result of a successful update.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    public sealed record Response(Guid PlanId);
}
