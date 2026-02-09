using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Promotions.Events;

/// <summary>
/// Outbox integration event published when a promotion is created.
/// </summary>
/// <param name="PromotionId">The created promotion id.</param>
/// <param name="PlanId">The plan id the promotion belongs to.</param>
/// <param name="Channel">The channel the promotion applies to.</param>
/// <param name="Label">The promotion label/headline.</param>
/// <param name="Note">The promotion descriptive note.</param>
/// <param name="StartsOn">When the promotion becomes active (UTC).</param>
/// <param name="EndsOn">When the promotion stops being active (UTC).</param>
/// <param name="OccurredOn">When the promotion was created (UTC).</param>
[OutboxEvent("billing.promotions.created")]
public sealed record PromotionCreated(
    Guid PromotionId,
    Guid PlanId,
    string Channel,
    string Label,
    string Note,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn,
    DateTimeOffset OccurredOn) : IOutboxEvent;
