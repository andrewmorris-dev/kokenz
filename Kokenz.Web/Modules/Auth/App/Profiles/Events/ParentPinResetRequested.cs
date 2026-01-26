using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentPinResetRequested = Kokenz.Web.Modules.Auth.Domain.Events.ParentPinResetRequested;
using SharedParentPinResetRequested = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinResetRequested;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

public sealed class ParentPinResetRequested(IOutboxQueue outbox) : IEventHandler<DomainParentPinResetRequested>
{
    public Task Handle(DomainParentPinResetRequested domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedParentPinResetRequested(
            domainEvent.Email,
            domainEvent.ResetToken,
            domainEvent.DateOccurred,
            domainEvent.RequestId);

        outbox.Enqueue(integrationEvent, domainEvent.RequestId.ToString("N"));
        return Task.CompletedTask;
    }
}
