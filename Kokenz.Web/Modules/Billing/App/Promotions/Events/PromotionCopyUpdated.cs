using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPromotionCopyUpdated = Kokenz.Web.Modules.Billing.Domain.Events.PromotionCopyUpdated;
using SharedPromotionCopyUpdated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionCopyUpdated;

namespace Kokenz.Web.Modules.Billing.App.Promotions.Events;

/// <summary>
/// Publishes an outbox integration event when a promotion's display text changes.
/// </summary>
public sealed class PromotionCopyUpdated(IOutboxQueue outbox) : IEventHandler<DomainPromotionCopyUpdated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPromotionCopyUpdated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPromotionCopyUpdated(
            domainEvent.PromotionId,
            domainEvent.PlanId,
            domainEvent.Label,
            domainEvent.Note,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
