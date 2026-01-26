using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanRenamed = Kokenz.Web.Modules.Billing.Domain.Events.PlanRenamed;
using SharedPlanRenamed = Kokenz.Web.Shared.Billing.Plans.Events.PlanRenamed;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

public sealed class PlanRenamed(IOutboxQueue outbox) : IEventHandler<DomainPlanRenamed>
{
    public Task Handle(DomainPlanRenamed domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPlanRenamed(
            domainEvent.PlanId,
            domainEvent.DisplayName,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
