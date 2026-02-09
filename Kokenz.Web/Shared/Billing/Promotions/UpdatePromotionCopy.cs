namespace Kokenz.Web.Shared.Billing.Promotions;

/// <summary>
/// Defines the shared request/response contract for updating promotion label and note text.
/// </summary>
public class UpdatePromotionCopy
{
    /// <summary>
    /// Request to update promotion display text.
    /// </summary>
    /// <param name="PromotionId">The promotion id.</param>
    /// <param name="Label">Updated headline text.</param>
    /// <param name="Note">Updated descriptive text.</param>
    public sealed record Request(Guid PromotionId, string Label, string Note);

    /// <summary>
    /// Result of a successful update.
    /// </summary>
    /// <param name="PromotionId">The promotion id.</param>
    public sealed record Response(Guid PromotionId);
}
