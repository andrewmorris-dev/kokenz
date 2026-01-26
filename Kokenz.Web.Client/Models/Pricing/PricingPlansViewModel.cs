namespace Kokenz.Web.Client.Models.Pricing;

public sealed record PricingPlanViewModel(
    string Id,
    string Key,
    Guid? PlanId,
    string Name,
    string OfferLabel,
    string Heading,
    string Badge,
    string OfferNote,
    bool IsVisible,
    IReadOnlyList<PricingOptionViewModel> PricingOptions,
    IReadOnlyList<PricingFeatureViewModel> Features);

public sealed record PricingOptionViewModel(
    string Id,
    string Label,
    string Price,
    string PriceSuffix,
    Guid? PriceId);

public sealed record PricingFeatureViewModel(string Text, bool Included);
