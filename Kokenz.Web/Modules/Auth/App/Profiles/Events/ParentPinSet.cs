using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentPinSet = Kokenz.Web.Modules.Auth.Domain.Events.ParentPinSet;
using SharedParentPinSet = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinSet;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

public sealed class ParentPinSet(IOutboxQueue outbox) : IEventHandler<DomainParentPinSet>
{
    public Task Handle(DomainParentPinSet domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedParentPinSet(
            domainEvent.ProfileId,
            domainEvent.HouseholdId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
