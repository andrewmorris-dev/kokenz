namespace Kokenz.Web.Shared.Billing.Plans;

public class ActivatePlan
{
    public sealed record Request(Guid PlanId);

    public sealed record Response(Guid PlanId, bool IsActive);
}
