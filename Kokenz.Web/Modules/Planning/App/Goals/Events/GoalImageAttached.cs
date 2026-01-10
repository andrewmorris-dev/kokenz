using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainGoalImageAttached = Kokenz.Web.Modules.Planning.Domain.Events.GoalImageAttached;
using SharedGoalImageAttached = Kokenz.Web.Shared.Planning.Goals.Events.GoalImageAttached;

namespace Kokenz.Web.Modules.Planning.App.Goals.Events;

public sealed class GoalImageAttached(IOutboxQueue outbox) : IEventHandler<DomainGoalImageAttached>
{
    public Task Handle(DomainGoalImageAttached domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedGoalImageAttached(
            domainEvent.GoalId,
            domainEvent.AssetId,
            domainEvent.PreviousAssetId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
