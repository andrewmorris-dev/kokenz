using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentPinChanged = Kokenz.Web.Modules.Auth.Domain.Events.ParentPinChanged;
using SharedParentPinChanged = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinChanged;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

public sealed class ParentPinChanged(IOutboxQueue outbox) : IEventHandler<DomainParentPinChanged>
{
    public Task Handle(DomainParentPinChanged domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedParentPinChanged(
            domainEvent.ProfileId,
            domainEvent.HouseholdId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
