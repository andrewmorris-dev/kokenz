namespace Kokenz.Web.Shared.Billing.Plans;

/// <summary>
/// Defines the shared request/response contract for creating a billing plan.
/// </summary>
public class CreatePlan
{
    /// <summary>
    /// Request to create a plan.
    /// </summary>
    /// <param name="Key">A stable key used to identify the plan.</param>
    /// <param name="DisplayName">Human-friendly plan name.</param>
    /// <param name="Type">The plan type (for example subscription vs one-time).</param>
    /// <param name="TrialDays">Trial days for subscription plans.</param>
    /// <param name="IsDefault">Whether this plan should become the default plan.</param>
    public sealed record Request(
        string Key,
        string DisplayName,
        string Type,
        int TrialDays,
        bool IsDefault);

    /// <summary>
    /// Result of a successful create operation.
    /// </summary>
    /// <param name="PlanId">The id of the created plan.</param>
    public sealed record Response(Guid PlanId);
}
