using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPromotionActivated = Kokenz.Web.Modules.Billing.Domain.Events.PromotionActivated;
using SharedPromotionActivated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionActivated;

namespace Kokenz.Web.Modules.Billing.App.Promotions.Events;

/// <summary>
/// Publishes an outbox integration event when a promotion is activated.
/// </summary>
public sealed class PromotionActivated(IOutboxQueue outbox) : IEventHandler<DomainPromotionActivated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPromotionActivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPromotionActivated(
            domainEvent.PromotionId,
            domainEvent.PlanId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
