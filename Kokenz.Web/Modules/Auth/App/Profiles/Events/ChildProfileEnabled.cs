using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainChildProfileEnabled = Kokenz.Web.Modules.Auth.Domain.Events.ChildProfileEnabled;
using SharedChildProfileEnabled = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileEnabled;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

public sealed class ChildProfileEnabled(IOutboxQueue outbox) : IEventHandler<DomainChildProfileEnabled>
{
    public Task Handle(DomainChildProfileEnabled domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedChildProfileEnabled(
            domainEvent.ProfileId,
            domainEvent.HouseholdId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
