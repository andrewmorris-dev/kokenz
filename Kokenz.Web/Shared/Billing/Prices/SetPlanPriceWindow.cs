namespace Kokenz.Web.Shared.Billing.Prices;

public class SetPlanPriceWindow
{
    public sealed record Request(Guid PlanPriceId, DateTimeOffset? StartsOn, DateTimeOffset? EndsOn);

    public sealed record Response(Guid PlanPriceId);
}
