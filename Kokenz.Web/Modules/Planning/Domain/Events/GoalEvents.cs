using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Planning.Domain.Events;

public sealed record GoalCreated(Guid GoalId, string Name) : Event;