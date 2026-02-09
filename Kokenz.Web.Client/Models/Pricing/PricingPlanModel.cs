namespace Kokenz.Web.Client.Models.Pricing;

public sealed record PricingPlanModel(
    Guid Id,
    string Key,
    string DisplayName,
    string Type,
    int TrialDays,
    bool IsDefault,
    IReadOnlyList<PricingPlanPriceModel> Prices,
    IReadOnlyList<PricingPromotionModel> Promotions);