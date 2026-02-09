using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentProfileCreated = Kokenz.Web.Modules.Auth.Domain.Events.ParentProfileCreated;
using SharedParentProfileCreated = Kokenz.Web.Shared.Auth.Profiles.Events.ParentProfileCreated;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

public sealed class ParentProfileCreated(IOutboxQueue outbox) : IEventHandler<DomainParentProfileCreated>
{
    public Task Handle(DomainParentProfileCreated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedParentProfileCreated(
            domainEvent.ProfileId,
            domainEvent.HouseholdId,
            domainEvent.DisplayName,
            "parent",
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
