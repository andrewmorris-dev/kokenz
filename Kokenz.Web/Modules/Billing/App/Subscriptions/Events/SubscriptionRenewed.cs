using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainSubscriptionRenewed = Kokenz.Web.Modules.Billing.Domain.Events.SubscriptionRenewed;
using SharedSubscriptionRenewed = Kokenz.Web.Shared.Billing.Subscriptions.Events.SubscriptionRenewed;

namespace Kokenz.Web.Modules.Billing.App.Subscriptions.Events;

public sealed class SubscriptionRenewed(IOutboxQueue outbox) : IEventHandler<DomainSubscriptionRenewed>
{
    public Task Handle(DomainSubscriptionRenewed domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedSubscriptionRenewed(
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
