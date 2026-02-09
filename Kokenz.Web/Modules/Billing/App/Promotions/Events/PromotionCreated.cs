using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPromotionCreated = Kokenz.Web.Modules.Billing.Domain.Events.PromotionCreated;
using SharedPromotionCreated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionCreated;

namespace Kokenz.Web.Modules.Billing.App.Promotions.Events;

/// <summary>
/// Publishes an outbox integration event when a promotion is created.
/// </summary>
public sealed class PromotionCreated(IOutboxQueue outbox) : IEventHandler<DomainPromotionCreated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPromotionCreated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPromotionCreated(
            domainEvent.PromotionId,
            domainEvent.PlanId,
            domainEvent.Channel.ToString().ToLowerInvariant(),
            domainEvent.Label,
            domainEvent.Note,
            domainEvent.StartsOn,
            domainEvent.EndsOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
