namespace Kokenz.Web.Shared.Billing.Plans;

public class RenamePlan
{
    public sealed record Request(Guid PlanId, string DisplayName);

    public sealed record Response(Guid PlanId);
}
