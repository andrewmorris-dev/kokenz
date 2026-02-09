using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPlanRenamed = Kokenz.Web.Modules.Billing.Domain.Events.PlanRenamed;
using SharedPlanRenamed = Kokenz.Web.Shared.Billing.Plans.Events.PlanRenamed;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

/// <summary>
/// Publishes an outbox integration event when a plan's display name changes.
/// </summary>
public sealed class PlanRenamed(IOutboxQueue outbox) : IEventHandler<DomainPlanRenamed>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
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
