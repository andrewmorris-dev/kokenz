using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainChoreOccurrenceApproved = Kokenz.Web.Modules.Planning.Domain.Events.ChoreOccurrenceApproved;
using SharedChoreTokensEarned = Kokenz.Web.Shared.Planning.Chores.Events.ChoreTokensEarned;

namespace Kokenz.Web.Modules.Planning.App.Chores.Events;

/// <summary>
/// Enqueues an outbox integration event when a chore occurrence is approved.
/// </summary>
public sealed class ChoreOccurrenceApproved(IOutboxQueue outbox) : IEventHandler<DomainChoreOccurrenceApproved>
{
    public Task Handle(DomainChoreOccurrenceApproved domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedChoreTokensEarned(
            domainEvent.HouseholdId,
            domainEvent.ChildProfileId,
            domainEvent.ActorProfileId,
            domainEvent.OccurrenceId,
            domainEvent.ChoreName,
            domainEvent.TokenAmount,
            domainEvent.ApprovedOnUtc);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}

