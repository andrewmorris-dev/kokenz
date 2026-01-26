using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanCreated = Kokenz.Web.Modules.Billing.Domain.Events.PlanCreated;
using SharedPlanCreated = Kokenz.Web.Shared.Billing.Plans.Events.PlanCreated;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

public sealed class PlanCreated(IOutboxQueue outbox) : IEventHandler<DomainPlanCreated>
{
    public Task Handle(DomainPlanCreated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanCreated(
            domainEvent.PlanId,
            domainEvent.Key,
            domainEvent.DisplayName,
            domainEvent.Type.ToString().ToLowerInvariant(),
            domainEvent.TrialDays,
            domainEvent.IsDefault,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
