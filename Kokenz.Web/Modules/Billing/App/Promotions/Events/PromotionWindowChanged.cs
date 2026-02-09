using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPromotionWindowChanged = Kokenz.Web.Modules.Billing.Domain.Events.PromotionWindowChanged;
using SharedPromotionWindowChanged = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionWindowChanged;

namespace Kokenz.Web.Modules.Billing.App.Promotions.Events;

/// <summary>
/// Publishes an outbox integration event when a promotion availability window changes.
/// </summary>
public sealed class PromotionWindowChanged(IOutboxQueue outbox) : IEventHandler<DomainPromotionWindowChanged>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPromotionWindowChanged domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPromotionWindowChanged(
            domainEvent.PromotionId,
            domainEvent.PlanId,
            domainEvent.StartsOn,
            domainEvent.EndsOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
