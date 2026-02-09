namespace Kokenz.Web.Shared.Billing.Promotions;

/// <summary>
/// Defines the shared request/response contract for creating a promotion for a plan.
/// </summary>
public class CreatePromotion
{
    /// <summary>
    /// Request to create a promotion that can be displayed alongside plan pricing.
    /// </summary>
    /// <param name="PlanId">The plan id the promotion belongs to.</param>
    /// <param name="Channel">The channel the promotion applies to (for example web).</param>
    /// <param name="Label">A short headline for the promotion.</param>
    /// <param name="Note">Additional descriptive text for the promotion.</param>
    /// <param name="StartsOn">Optional time when the promotion becomes active (UTC).</param>
    /// <param name="EndsOn">Optional time when the promotion stops being active (UTC).</param>
    public sealed record Request(
        Guid PlanId,
        string Channel,
        string Label,
        string Note,
        DateTimeOffset? StartsOn,
        DateTimeOffset? EndsOn);

    /// <summary>
    /// Result of a successful create operation.
    /// </summary>
    /// <param name="PromotionId">The created promotion id.</param>
    public sealed record Response(Guid PromotionId);
}
