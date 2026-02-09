using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentPinChanged = Kokenz.Web.Modules.Auth.Domain.Events.ParentPinChanged;
using SharedParentPinChanged = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinChanged;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

/// <summary>
/// Enqueues an outbox integration event when a parent PIN is changed.
/// </summary>
public sealed class ParentPinChanged(IOutboxQueue outbox) : IEventHandler<DomainParentPinChanged>
{
    /// <summary>
    /// Handles the domain event by translating it to an outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
