namespace Kokenz.Web.Shared.Billing.Promotions;

/// <summary>
/// Defines the shared request/response contract for deactivating a promotion.
/// </summary>
public class DeactivatePromotion
{
    /// <summary>
    /// Request to deactivate a promotion.
    /// </summary>
    /// <param name="PromotionId">The promotion id.</param>
    public sealed record Request(Guid PromotionId);

    /// <summary>
    /// Result of a deactivate operation.
    /// </summary>
    /// <param name="PromotionId">The promotion id.</param>
    /// <param name="IsActive">Whether the promotion is active after the operation completes.</param>
    public sealed record Response(Guid PromotionId, bool IsActive);
}
