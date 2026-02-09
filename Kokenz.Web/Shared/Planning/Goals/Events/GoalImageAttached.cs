using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Planning.Goals.Events;

/// <summary>
/// Outbox integration event published when a goal image is attached or replaced in the Planning module.
/// </summary>
/// <remarks>
/// This event is enqueued to the outbox by the Planning module and is intended for asynchronous consumption
/// by other modules and external systems.
/// </remarks>
/// <param name="GoalId">The id of the goal that was updated.</param>
/// <param name="AssetId">The newly attached media asset id.</param>
/// <param name="PreviousAssetId">The previously attached asset id, if one existed.</param>
/// <param name="OccurredOn">When the image was attached (UTC).</param>
[OutboxEvent("planning.goals.image-attached")]
public sealed record GoalImageAttached(
    Guid GoalId,
    Guid AssetId,
    Guid? PreviousAssetId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
