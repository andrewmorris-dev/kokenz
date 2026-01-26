namespace Kokenz.Web.Shared.Billing.Plans;

public class CreatePlan
{
    public sealed record Request(
        string Key,
        string DisplayName,
        string Type,
        int TrialDays,
        bool IsDefault);

    public sealed record Response(Guid PlanId);
}
