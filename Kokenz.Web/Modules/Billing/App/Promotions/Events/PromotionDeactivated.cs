using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPromotionDeactivated = Kokenz.Web.Modules.Billing.Domain.Events.PromotionDeactivated;
using SharedPromotionDeactivated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionDeactivated;

namespace Kokenz.Web.Modules.Billing.App.Promotions.Events;

/// <summary>
/// Publishes an outbox integration event when a promotion is deactivated.
/// </summary>
public sealed class PromotionDeactivated(IOutboxQueue outbox) : IEventHandler<DomainPromotionDeactivated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPromotionDeactivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPromotionDeactivated(
            domainEvent.PromotionId,
            domainEvent.PlanId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
