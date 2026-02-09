using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainGoalCreated = Kokenz.Web.Modules.Planning.Domain.Events.GoalCreated;
using SharedGoalCreated = Kokenz.Web.Shared.Planning.Goals.Events.GoalCreated;

namespace Kokenz.Web.Modules.Planning.App.Goals.Events;

/// <summary>
/// Enqueues an outbox integration event when a goal is created.
/// </summary>
/// <remarks>
/// Translates the Planning domain event into a <see cref="SharedGoalCreated"/> integration event and stores it in the outbox
/// for asynchronous dispatch.
/// </remarks>
public sealed class GoalCreated(IOutboxQueue outbox) : IEventHandler<DomainGoalCreated>
{
    /// <summary>
    /// Handles the domain event by enqueuing the corresponding outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task Handle(DomainGoalCreated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedGoalCreated(
            domainEvent.GoalId,
            domainEvent.Name,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
