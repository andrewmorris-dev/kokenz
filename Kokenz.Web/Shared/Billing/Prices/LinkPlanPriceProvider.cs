namespace Kokenz.Web.Shared.Billing.Prices;

public class LinkPlanPriceProvider
{
    public sealed record Request(Guid PlanPriceId, string ProviderProductId, string? ProviderPriceId);

    public sealed record Response(Guid PlanPriceId);
}
