namespace Kokenz.Web.Client.Models.Pricing;

public sealed record PricingPlanPriceModel(
    Guid Id,
    string Interval,
    string Channel,
    string Currency,
    int AmountCents,
    string Provider,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn);