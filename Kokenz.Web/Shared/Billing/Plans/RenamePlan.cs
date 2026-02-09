namespace Kokenz.Web.Shared.Billing.Plans;

/// <summary>
/// Defines the shared request/response contract for renaming a plan.
/// </summary>
public class RenamePlan
{
    /// <summary>
    /// Request to rename a plan.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    /// <param name="DisplayName">The new display name.</param>
    public sealed record Request(Guid PlanId, string DisplayName);

    /// <summary>
    /// Result of a successful rename operation.
    /// </summary>
    /// <param name="PlanId">The plan identifier.</param>
    public sealed record Response(Guid PlanId);
}
