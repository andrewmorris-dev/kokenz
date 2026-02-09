using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanPriceDeactivated = Kokenz.Web.Modules.Billing.Domain.Events.PlanPriceDeactivated;
using SharedPlanPriceDeactivated = Kokenz.Web.Shared.Billing.Prices.Events.PlanPriceDeactivated;

namespace Kokenz.Web.Modules.Billing.App.Prices.Events;

/// <summary>
/// Publishes an outbox integration event when a plan price is deactivated.
/// </summary>
public sealed class PlanPriceDeactivated(IOutboxQueue outbox) : IEventHandler<DomainPlanPriceDeactivated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPlanPriceDeactivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanPriceDeactivated(
            domainEvent.PlanPriceId,
            domainEvent.PlanId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
