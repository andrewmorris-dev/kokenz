using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanPriceCreated = Kokenz.Web.Modules.Billing.Domain.Events.PlanPriceCreated;
using SharedPlanPriceCreated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceCreated;

namespace Kokenz.Web.Modules.Billing.App.Prices.Events;

/// <summary>
/// Publishes an outbox integration event when a plan price is created.
/// </summary>
public sealed class PlanPriceCreated(IOutboxQueue outbox) : IEventHandler<DomainPlanPriceCreated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPlanPriceCreated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanPriceCreated(
            domainEvent.PlanPriceId,
            domainEvent.PlanId,
            domainEvent.Interval.ToString().ToLowerInvariant(),
            domainEvent.Channel.ToString().ToLowerInvariant(),
            domainEvent.Currency,
            domainEvent.AmountCents,
            domainEvent.Provider.ToString().ToLowerInvariant(),
            domainEvent.ProviderProductId,
            domainEvent.ProviderPriceId,
            domainEvent.StartsOn,
            domainEvent.EndsOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
