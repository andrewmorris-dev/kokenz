using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Planning.Goals.Events;

[OutboxEvent("planning.goals.created")]
public sealed record GoalCreated(Guid GoalId, string Name, DateTimeOffset OccurredOn) : IOutboxEvent;
