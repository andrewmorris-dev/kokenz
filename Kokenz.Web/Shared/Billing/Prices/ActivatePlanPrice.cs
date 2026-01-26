namespace Kokenz.Web.Shared.Billing.Prices;

public class ActivatePlanPrice
{
    public sealed record Request(Guid PlanPriceId);

    public sealed record Response(Guid PlanPriceId, bool IsActive);
}
