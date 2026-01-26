namespace Kokenz.Web.Shared.Billing.Promotions;

public class DeactivatePromotion
{
    public sealed record Request(Guid PromotionId);

    public sealed record Response(Guid PromotionId, bool IsActive);
}
