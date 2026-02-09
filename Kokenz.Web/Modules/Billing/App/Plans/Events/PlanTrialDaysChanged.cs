using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanTrialDaysChanged = Kokenz.Web.Modules.Billing.Domain.Events.PlanTrialDaysChanged;
using SharedPlanTrialDaysChanged = Kokenz.Web.Shared.Billing.Plans.Events.PlanTrialDaysChanged;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

/// <summary>
/// Publishes an outbox integration event when a plan's trial-days setting changes.
/// </summary>
public sealed class PlanTrialDaysChanged(IOutboxQueue outbox) : IEventHandler<DomainPlanTrialDaysChanged>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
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
