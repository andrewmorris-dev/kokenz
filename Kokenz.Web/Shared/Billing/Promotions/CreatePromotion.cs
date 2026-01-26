namespace Kokenz.Web.Shared.Billing.Promotions;

public class CreatePromotion
{
    public sealed record Request(
        Guid PlanId,
        string Channel,
        string Label,
        string Note,
        DateTimeOffset? StartsOn,
        DateTimeOffset? EndsOn);

    public sealed record Response(Guid PromotionId);
}
