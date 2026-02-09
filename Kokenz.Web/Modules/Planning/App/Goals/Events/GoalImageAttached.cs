using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainGoalImageAttached = Kokenz.Web.Modules.Planning.Domain.Events.GoalImageAttached;
using SharedGoalImageAttached = Kokenz.Web.Shared.Planning.Goals.Events.GoalImageAttached;

namespace Kokenz.Web.Modules.Planning.App.Goals.Events;

/// <summary>
/// Enqueues an outbox integration event when a goal image is attached or replaced.
/// </summary>
/// <remarks>
/// Translates the Planning domain event into a <see cref="SharedGoalImageAttached"/> integration event and stores it in the outbox
/// for asynchronous dispatch.
/// </remarks>
public sealed class GoalImageAttached(IOutboxQueue outbox) : IEventHandler<DomainGoalImageAttached>
{
    /// <summary>
    /// Handles the domain event by enqueuing the corresponding outbox integration event.
    /// </summary>
    /// <param name="domainEvent">The domain event to translate and enqueue.</param>
    /// <param name="cancellationToken">Token used to cancel the operation.</param>
    public Task Handle(DomainGoalImageAttached domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedGoalImageAttached(
            domainEvent.GoalId,
            domainEvent.AssetId,
            domainEvent.PreviousAssetId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
