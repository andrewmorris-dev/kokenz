using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainChildProfileCreated = Kokenz.Web.Modules.Auth.Domain.Events.ChildProfileCreated;
using SharedChildProfileCreated = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileCreated;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

public sealed class ChildProfileCreated(IOutboxQueue outbox) : IEventHandler<DomainChildProfileCreated>
{
    public Task Handle(DomainChildProfileCreated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedChildProfileCreated(
            domainEvent.ProfileId,
            domainEvent.HouseholdId,
            domainEvent.DisplayName,
            "child",
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
