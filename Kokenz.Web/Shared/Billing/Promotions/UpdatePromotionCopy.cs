namespace Kokenz.Web.Shared.Billing.Promotions;

public class UpdatePromotionCopy
{
    public sealed record Request(Guid PromotionId, string Label, string Note);

    public sealed record Response(Guid PromotionId);
}
