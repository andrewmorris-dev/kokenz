using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainParentPinResetRequested = Kokenz.Web.Modules.Auth.Domain.Events.ParentPinResetRequested;
using SharedParentPinResetRequested = Kokenz.Web.Shared.Auth.Profiles.Events.ParentPinResetRequested;

namespace Kokenz.Web.Modules.Auth.App.Profiles.Events;

/// <summary>
/// Enqueues an outbox integration event when a parent PIN reset is requested.
/// </summary>
public sealed class ParentPinResetRequested(IOutboxQueue outbox) : IEventHandler<DomainParentPinResetRequested>
{
    /// <summary>
    /// Handles the domain event by translating it to an outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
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
