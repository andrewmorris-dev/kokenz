using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentPinResetCompleted = Kokenz.Web.Modules.Auth.Domain.Events.ParentPinResetCompleted;
using SharedParentPinResetCompleted = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinResetCompleted;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

public sealed class ParentPinResetCompleted(IOutboxQueue outbox) : IEventHandler<DomainParentPinResetCompleted>
{
    public Task Handle(DomainParentPinResetCompleted domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedParentPinResetCompleted(
            domainEvent.ProfileId,
            domainEvent.HouseholdId,
            domainEvent.Email,
            domainEvent.DateOccurred,
            domainEvent.RequestId);

        outbox.Enqueue(integrationEvent, domainEvent.RequestId.ToString("N"));
        return Task.CompletedTask;
    }
}
