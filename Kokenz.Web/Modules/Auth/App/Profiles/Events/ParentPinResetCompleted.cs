using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentPinResetCompleted = Kokenz.Web.Modules.Auth.Domain.Events.ParentPinResetCompleted;
using SharedParentPinResetCompleted = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinResetCompleted;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

/// <summary>
/// Enqueues an outbox integration event when a parent PIN reset is completed.
/// </summary>
public sealed class ParentPinResetCompleted(IOutboxQueue outbox) : IEventHandler<DomainParentPinResetCompleted>
{
    /// <summary>
    /// Handles the domain event by translating it to an outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
