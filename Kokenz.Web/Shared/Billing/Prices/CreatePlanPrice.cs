namespace Kokenz.Web.Shared.Billing.Prices;

public class CreatePlanPrice
{
    public sealed record Request(
        Guid PlanId,
        string Interval,
        string Channel,
        string Currency,
        int AmountCents,
        string Provider,
        string? ProviderProductId,
        string? ProviderPriceId,
        DateTimeOffset? StartsOn,
        DateTimeOffset? EndsOn);

    public sealed record Response(Guid PlanPriceId);
}
