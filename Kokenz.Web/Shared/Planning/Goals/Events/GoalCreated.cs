using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Planning.Goals.Events;

/// <summary>
/// Outbox integration event published when a goal is created in the Planning module.
/// </summary>
/// <remarks>
/// This event is enqueued to the outbox by the Planning module and is intended for asynchronous consumption
/// by other modules and external systems.
/// </remarks>
/// <param name="GoalId">The id of the created goal.</param>
/// <param name="Name">The goal name.</param>
/// <param name="OccurredOn">When the goal was created (UTC).</param>
[OutboxEvent("planning.goals.created")]
public sealed record GoalCreated(Guid GoalId, string Name, DateTimeOffset OccurredOn) : IOutboxEvent;
