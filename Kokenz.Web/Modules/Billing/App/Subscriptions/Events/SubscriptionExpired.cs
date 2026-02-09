using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainSubscriptionExpired = Kokenz.Web.Modules.Billing.Domain.Events.SubscriptionExpired;
using SharedSubscriptionExpired = Kokenz.Web.Shared.Billing.Subscriptions.Events.SubscriptionExpired;

namespace Kokenz.Web.Modules.Billing.App.Subscriptions.Events;

/// <summary>
/// Publishes an outbox integration event when a subscription expires.
/// </summary>
public sealed class SubscriptionExpired(IOutboxQueue outbox) : IEventHandler<DomainSubscriptionExpired>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainSubscriptionExpired domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedSubscriptionExpired(
            domainEvent.SubscriptionId,
            domainEvent.UserId,
            domainEvent.PlanId,
            domainEvent.Provider.ToString().ToLowerInvariant(),
            domainEvent.ProviderSubscriptionId,
            domainEvent.CurrentPeriodStartsOn,
            domainEvent.CurrentPeriodEndsOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
