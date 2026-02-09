namespace Kokenz.Web.Client.Models.Pricing;

public sealed record PricingOptionViewModel(
    string Id,
    string Label,
    string Price,
    string PriceSuffix,
    Guid? PriceId);