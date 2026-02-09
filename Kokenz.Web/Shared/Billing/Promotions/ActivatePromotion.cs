namespace Kokenz.Web.Shared.Billing.Promotions;

/// <summary>
/// Defines the shared request/response contract for activating a promotion.
/// </summary>
public class ActivatePromotion
{
    /// <summary>
    /// Request to activate a promotion.
    /// </summary>
    /// <param name="PromotionId">The promotion id.</param>
    public sealed record Request(Guid PromotionId);

    /// <summary>
    /// Result of an activate operation.
    /// </summary>
    /// <param name="PromotionId">The promotion id.</param>
    /// <param name="IsActive">Whether the promotion is active after the operation completes.</param>
    public sealed record Response(Guid PromotionId, bool IsActive);
}
