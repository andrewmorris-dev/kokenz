using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanActivated = Kokenz.Web.Modules.Billing.Domain.Events.PlanActivated;
using SharedPlanActivated = Kokenz.Web.Shared.Billing.Plans.Events.PlanActivated;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

public sealed class PlanActivated(IOutboxQueue outbox) : IEventHandler<DomainPlanActivated>
{
    public Task Handle(DomainPlanActivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanActivated(
            domainEvent.PlanId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
