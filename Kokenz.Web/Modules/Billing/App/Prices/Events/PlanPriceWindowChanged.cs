using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanPriceWindowChanged = Kokenz.Web.Modules.Billing.Domain.Events.PlanPriceWindowChanged;
using SharedPlanPriceWindowChanged = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceWindowChanged;

namespace Kokenz.Web.Modules.Billing.App.Prices.Events;

public sealed class PlanPriceWindowChanged(IOutboxQueue outbox) : IEventHandler<DomainPlanPriceWindowChanged>
{
    public Task Handle(DomainPlanPriceWindowChanged domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanPriceWindowChanged(
            domainEvent.PlanPriceId,
            domainEvent.PlanId,
            domainEvent.StartsOn,
            domainEvent.EndsOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
