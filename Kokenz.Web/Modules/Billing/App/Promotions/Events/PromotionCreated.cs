using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPromotionCreated = Kokenz.Web.Modules.Billing.Domain.Events.PromotionCreated;
using SharedPromotionCreated = Kokenz.Web.Shared.Billing.Promotions.Events.PromotionCreated;

namespace Kokenz.Web.Modules.Billing.App.Promotions.Events;

public sealed class PromotionCreated(IOutboxQueue outbox) : IEventHandler<DomainPromotionCreated>
{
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
