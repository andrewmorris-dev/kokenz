using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentProfileCreated = Kokenz.Web.Modules.Auth.Domain.Events.ParentProfileCreated;
using SharedParentProfileCreated = Kokenz.Web.Shared.Auth.Profiles.Events.ParentProfileCreated;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

/// <summary>
/// Enqueues an outbox integration event when a parent profile is created.
/// </summary>
public sealed class ParentProfileCreated(IOutboxQueue outbox) : IEventHandler<DomainParentProfileCreated>
{
    /// <summary>
    /// Handles the domain event by translating it to an outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
