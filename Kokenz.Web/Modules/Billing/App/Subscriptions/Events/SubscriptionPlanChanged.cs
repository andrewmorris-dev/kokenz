using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainSubscriptionPlanChanged = Kokenz.Web.Modules.Billing.Domain.Events.SubscriptionPlanChanged;
using SharedSubscriptionPlanChanged = Kokenz.Web.Shared.Billing.Subscriptions.Events.SubscriptionPlanChanged;

namespace Kokenz.Web.Modules.Billing.App.Subscriptions.Events;

/// <summary>
/// Publishes an outbox integration event when a subscription changes from one plan to another.
/// </summary>
public sealed class SubscriptionPlanChanged(IOutboxQueue outbox) : IEventHandler<DomainSubscriptionPlanChanged>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainSubscriptionPlanChanged domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedSubscriptionPlanChanged(
            domainEvent.SubscriptionId,
            domainEvent.UserId,
            domainEvent.PreviousPlanId,
            domainEvent.NewPlanId,
            domainEvent.Provider.ToString().ToLowerInvariant(),
            domainEvent.ProviderSubscriptionId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
