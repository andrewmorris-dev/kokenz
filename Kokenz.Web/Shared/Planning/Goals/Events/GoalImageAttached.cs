using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Planning.Goals.Events;

[OutboxEvent("planning.goals.image-attached")]
public sealed record GoalImageAttached(
    Guid GoalId,
    Guid AssetId,
    Guid? PreviousAssetId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
