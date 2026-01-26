using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPromotionDeactivated = Kokenz.Web.Modules.Billing.Domain.Events.PromotionDeactivated;
using SharedPromotionDeactivated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionDeactivated;

namespace Kokenz.Web.Modules.Billing.App.Promotions.Events;

public sealed class PromotionDeactivated(IOutboxQueue outbox) : IEventHandler<DomainPromotionDeactivated>
{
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
