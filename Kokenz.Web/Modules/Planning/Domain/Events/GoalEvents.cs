using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Planning.Domain.Events;

/// <summary>
/// Domain event raised when a goal is created.
/// </summary>
/// <param name="GoalId">The id of the created goal.</param>
/// <param name="Name">The normalized goal name.</param>
public sealed record GoalCreated(Guid GoalId, string Name) : Event;

/// <summary>
/// Domain event raised when a goal image is attached or replaced.
/// </summary>
/// <param name="GoalId">The id of the goal that was updated.</param>
/// <param name="AssetId">The newly attached media asset id.</param>
/// <param name="PreviousAssetId">The previously attached asset id, if one existed.</param>
public sealed record GoalImageAttached(Guid GoalId, Guid AssetId, Guid? PreviousAssetId) : Event;
