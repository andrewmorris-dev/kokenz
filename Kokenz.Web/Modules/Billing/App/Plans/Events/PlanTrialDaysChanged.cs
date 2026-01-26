using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanTrialDaysChanged = Kokenz.Web.Modules.Billing.Domain.Events.PlanTrialDaysChanged;
using SharedPlanTrialDaysChanged = Kokenz.Web.Shared.Billing.Plans.Events.PlanTrialDaysChanged;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

public sealed class PlanTrialDaysChanged(IOutboxQueue outbox) : IEventHandler<DomainPlanTrialDaysChanged>
{
    public Task Handle(DomainPlanTrialDaysChanged domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanTrialDaysChanged(
            domainEvent.PlanId,
            domainEvent.TrialDays,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
