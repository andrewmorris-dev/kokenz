using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainSubscriptionCanceled = Kokenz.Web.Modules.Billing.Domain.Events.SubscriptionCanceled;
using SharedSubscriptionCanceled = Kokenz.Web.Shared.Billing.Subscriptions.Events.SubscriptionCanceled;

namespace Kokenz.Web.Modules.Billing.App.Subscriptions.Events;

public sealed class SubscriptionCanceled(IOutboxQueue outbox) : IEventHandler<DomainSubscriptionCanceled>
{
    public Task Handle(DomainSubscriptionCanceled domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedSubscriptionCanceled(
            domainEvent.SubscriptionId,
            domainEvent.UserId,
            domainEvent.PlanId,
            domainEvent.Provider.ToString().ToLowerInvariant(),
            domainEvent.ProviderSubscriptionId,
            domainEvent.CurrentPeriodStartsOn,
            domainEvent.CurrentPeriodEndsOn,
            domainEvent.CanceledOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
