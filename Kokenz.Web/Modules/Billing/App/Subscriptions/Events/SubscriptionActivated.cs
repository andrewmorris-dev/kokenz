using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainSubscriptionActivated = Kokenz.Web.Modules.Billing.Domain.Events.SubscriptionActivated;
using SharedSubscriptionActivated = Kokenz.Web.Shared.Billing.Subscriptions.Events.SubscriptionActivated;

namespace Kokenz.Web.Modules.Billing.App.Subscriptions.Events;

/// <summary>
/// Publishes an outbox integration event when a subscription becomes active.
/// </summary>
public sealed class SubscriptionActivated(IOutboxQueue outbox) : IEventHandler<DomainSubscriptionActivated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainSubscriptionActivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedSubscriptionActivated(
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
