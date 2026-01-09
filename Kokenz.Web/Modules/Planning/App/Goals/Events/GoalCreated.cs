using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainGoalCreated = Kokenz.Web.Modules.Planning.Domain.Events.GoalCreated;
using SharedGoalCreated = Kokenz.Web.Shared.Planning.Goals.Events.GoalCreated;

namespace Kokenz.Web.Modules.Planning.App.Goals.Events;

public sealed class GoalCreated(IOutboxQueue outbox) : IEventHandler<DomainGoalCreated>
{
    public Task Handle(DomainGoalCreated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedGoalCreated(
            domainEvent.GoalId,
            domainEvent.Name,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
