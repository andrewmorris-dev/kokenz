using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanActivated = Kokenz.Web.Modules.Billing.Domain.Events.PlanActivated;
using SharedPlanActivated = Kokenz.Web.Shared.Billing.Plans.Events.PlanActivated;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

/// <summary>
/// Publishes an outbox integration event when a plan is activated.
/// </summary>
public sealed class PlanActivated(IOutboxQueue outbox) : IEventHandler<DomainPlanActivated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPlanActivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanActivated(
            domainEvent.PlanId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
