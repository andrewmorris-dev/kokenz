namespace Kokenz.Web.Client.Models.Pricing;

public sealed record PricingPageModel(IReadOnlyList<PricingPlanModel> Plans);

public sealed record PricingPlanModel(
    Guid Id,
    string Key,
    string DisplayName,
    string Type,
    int TrialDays,
    bool IsDefault,
    IReadOnlyList<PricingPlanPriceModel> Prices,
    IReadOnlyList<PricingPromotionModel> Promotions);

public sealed record PricingPlanPriceModel(
    Guid Id,
    string Interval,
    string Channel,
    string Currency,
    int AmountCents,
    string Provider,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn);

public sealed record PricingPromotionModel(
    Guid Id,
    string Channel,
    string Label,
    string Note,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn);
