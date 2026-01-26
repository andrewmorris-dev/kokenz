namespace Kokenz.Web.Shared.Billing.Plans;

public class SetPlanTrialDays
{
    public sealed record Request(Guid PlanId, int TrialDays);

    public sealed record Response(Guid PlanId);
}
