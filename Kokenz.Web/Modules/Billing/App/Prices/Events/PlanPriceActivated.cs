using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanPriceActivated = Kokenz.Web.Modules.Billing.Domain.Events.PlanPriceActivated;
using SharedPlanPriceActivated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceActivated;

namespace Kokenz.Web.Modules.Billing.App.Prices.Events;

/// <summary>
/// Publishes an outbox integration event when a plan price is activated.
/// </summary>
public sealed class PlanPriceActivated(IOutboxQueue outbox) : IEventHandler<DomainPlanPriceActivated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPlanPriceActivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanPriceActivated(
            domainEvent.PlanPriceId,
            domainEvent.PlanId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
