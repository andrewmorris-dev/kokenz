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