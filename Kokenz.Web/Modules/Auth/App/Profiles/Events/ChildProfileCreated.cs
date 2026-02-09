using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainChildProfileCreated = Kokenz.Web.Modules.Auth.Domain.Events.ChildProfileCreated;
using SharedChildProfileCreated = Kokenz.Web.Shared.Auth.Profiles.Events.ChildProfileCreated;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

/// <summary>
/// Enqueues an outbox integration event when a child profile is created.
/// </summary>
public sealed class ChildProfileCreated(IOutboxQueue outbox) : IEventHandler<DomainChildProfileCreated>
{
    /// <summary>
    /// Handles the domain event by translating it to an outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
