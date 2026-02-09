namespace Kokenz.Web.Client.Models.Pricing;

public sealed record PricingPromotionModel(
    Guid Id,
    string Channel,
    string Label,
    string Note,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn);