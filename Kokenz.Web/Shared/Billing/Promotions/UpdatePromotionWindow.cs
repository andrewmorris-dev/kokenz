namespace Kokenz.Web.Shared.Billing.Promotions;

/// <summary>
/// Defines the shared request/response contract for updating promotion start/end dates.
/// </summary>
public class UpdatePromotionWindow
{
    /// <summary>
    /// Request to set the start/end window for when a promotion is active.
    /// </summary>
    /// <param name="PromotionId">The promotion id.</param>
    /// <param name="StartsOn">When the promotion becomes active (UTC). <c>null</c> means immediately.</param>
    /// <param name="EndsOn">When the promotion stops being active (UTC). <c>null</c> means no end date.</param>
    public sealed record Request(Guid PromotionId, DateTimeOffset? StartsOn, DateTimeOffset? EndsOn);

    /// <summary>
    /// Result of a successful update.
    /// </summary>
    /// <param name="PromotionId">The promotion id.</param>
    public sealed record Response(Guid PromotionId);
}
