using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainChildProfileDisabled = Kokenz.Web.Modules.Auth.Domain.Events.ChildProfileDisabled;
using SharedChildProfileDisabled = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileDisabled;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

public sealed class ChildProfileDisabled(IOutboxQueue outbox) : IEventHandler<DomainChildProfileDisabled>
{
    public Task Handle(DomainChildProfileDisabled domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedChildProfileDisabled(
            domainEvent.ProfileId,
            domainEvent.HouseholdId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
