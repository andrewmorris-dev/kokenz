namespace Kokenz.Web.Shared.Billing.Promotions;

public class UpdatePromotionWindow
{
    public sealed record Request(Guid PromotionId, DateTimeOffset? StartsOn, DateTimeOffset? EndsOn);

    public sealed record Response(Guid PromotionId);
}
