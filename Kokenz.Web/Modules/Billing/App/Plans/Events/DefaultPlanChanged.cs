using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainDefaultPlanChanged = Kokenz.Web.Modules.Billing.Domain.Events.DefaultPlanChanged;
using SharedDefaultPlanChanged = Kokenz.Web.Shared.Billing.Plans.Events.DefaultPlanChanged;

namespace Kokenz.Web.Modules.Billing.App.Plans.Events;

/// <summary>
/// Publishes an outbox integration event when the default billing plan changes.
/// </summary>
public sealed class DefaultPlanChanged(IOutboxQueue outbox) : IEventHandler<DomainDefaultPlanChanged>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainDefaultPlanChanged domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedDefaultPlanChanged(
            domainEvent.PreviousPlanId,
            domainEvent.NewPlanId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
