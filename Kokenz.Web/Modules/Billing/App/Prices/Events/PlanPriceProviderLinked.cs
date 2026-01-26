using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanPriceProviderLinked = Kokenz.Web.Modules.Billing.Domain.Events.PlanPriceProviderLinked;
using SharedPlanPriceProviderLinked = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceProviderLinked;

namespace Kokenz.Web.Modules.Billing.App.Prices.Events;

public sealed class PlanPriceProviderLinked(IOutboxQueue outbox) : IEventHandler<DomainPlanPriceProviderLinked>
{
    public Task Handle(DomainPlanPriceProviderLinked domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanPriceProviderLinked(
            domainEvent.PlanPriceId,
            domainEvent.PlanId,
            domainEvent.Provider.ToString().ToLowerInvariant(),
            domainEvent.ProviderProductId,
            domainEvent.ProviderPriceId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
