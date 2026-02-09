using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanDeactivated = Kokenz.Web.Modules.Billing.Domain.Events.PlanDeactivated;
using SharedPlanDeactivated = Kokenz.Web.Shared.Billing.Plans.Events.PlanDeactivated;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

/// <summary>
/// Publishes an outbox integration event when a plan is deactivated.
/// </summary>
public sealed class PlanDeactivated(IOutboxQueue outbox) : IEventHandler<DomainPlanDeactivated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPlanDeactivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanDeactivated(
            domainEvent.PlanId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
