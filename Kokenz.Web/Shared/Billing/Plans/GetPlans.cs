namespace Kokenz.Web.Shared.Billing.Plans;

public class GetPlans
{
    public sealed record Request(string? Channel);

    public sealed record Response(IReadOnlyList<PlanSummary> Plans);

    public sealed record PlanSummary(
        Guid Id,
        string Key,
        string DisplayName,
        string Type,
        int TrialDays,
        bool IsDefault,
        IReadOnlyList<PriceSummary> Prices,
        IReadOnlyList<PromotionSummary> Promotions);

    public sealed record PriceSummary(
        Guid Id,
        string Interval,
        string Channel,
        string Currency,
        int AmountCents,
        string Provider,
        DateTimeOffset? StartsOn,
        DateTimeOffset? EndsOn);

    public sealed record PromotionSummary(
        Guid Id,
        string Channel,
        string Label,
        string Note,
        DateTimeOffset? StartsOn,
        DateTimeOffset? EndsOn);
}
