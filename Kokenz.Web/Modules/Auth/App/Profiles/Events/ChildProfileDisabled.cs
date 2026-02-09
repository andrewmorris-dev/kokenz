using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainChildProfileDisabled = Kokenz.Web.Modules.Auth.Domain.Events.ChildProfileDisabled;
using SharedChildProfileDisabled = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileDisabled;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

/// <summary>
/// Enqueues an outbox integration event when a child profile is disabled.
/// </summary>
public sealed class ChildProfileDisabled(IOutboxQueue outbox) : IEventHandler<DomainChildProfileDisabled>
{
    /// <summary>
    /// Handles the domain event by translating it to an outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
