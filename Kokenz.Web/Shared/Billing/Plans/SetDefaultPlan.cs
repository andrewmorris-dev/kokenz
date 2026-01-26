namespace Kokenz.Web.Shared.Billing.Plans;

public class SetDefaultPlan
{
    public sealed record Request(Guid PlanId);

    public sealed record Response(Guid PlanId);
}
