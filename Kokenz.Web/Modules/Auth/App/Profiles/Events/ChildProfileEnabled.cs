using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainChildProfileEnabled = Kokenz.Web.Modules.Auth.Domain.Events.ChildProfileEnabled;
using SharedChildProfileEnabled = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileEnabled;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

/// <summary>
/// Enqueues an outbox integration event when a child profile is enabled.
/// </summary>
public sealed class ChildProfileEnabled(IOutboxQueue outbox) : IEventHandler<DomainChildProfileEnabled>
{
    /// <summary>
    /// Handles the domain event by translating it to an outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
