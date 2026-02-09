namespace Kokenz.Web.Shared.Billing.Plans;

/// <summary>
/// Defines the shared request/response contract for listing plans, including prices and promotions.
/// </summary>
public class GetPlans
{
    /// <summary>
    /// Request to list plans.
    /// </summary>
    /// <param name="Channel">Optional channel filter (for example <c>web</c>).</param>
    public sealed record Request(string? Channel);

    /// <summary>
    /// Response containing plan summaries.
    /// </summary>
    /// <param name="Plans">The list of plans.</param>
    public sealed record Response(IReadOnlyList<PlanSummary> Plans);

    /// <summary>
    /// Summary view of a plan with associated prices and promotions.
    /// </summary>
    public sealed record PlanSummary(
        Guid Id,
        string Key,
        string DisplayName,
        string Type,
        int TrialDays,
        bool IsDefault,
        IReadOnlyList<PriceSummary> Prices,
        IReadOnlyList<PromotionSummary> Promotions);

    /// <summary>
    /// Summary view of a plan price.
    /// </summary>
    public sealed record PriceSummary(
        Guid Id,
        string Interval,
        string Channel,
        string Currency,
        int AmountCents,
        string Provider,
        DateTimeOffset? StartsOn,
        DateTimeOffset? EndsOn);

    /// <summary>
    /// Summary view of a promotion associated with a plan.
    /// </summary>
    public sealed record PromotionSummary(
        Guid Id,
        string Channel,
        string Label,
        string Note,
        DateTimeOffset? StartsOn,
        DateTimeOffset? EndsOn);
}
