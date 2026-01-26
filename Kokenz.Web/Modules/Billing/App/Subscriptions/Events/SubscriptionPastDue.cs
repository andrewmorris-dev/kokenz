using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainSubscriptionPastDue = Kokenz.Web.Modules.Billing.Domain.Events.SubscriptionPastDue;
using SharedSubscriptionPastDue = Kokenz.Web.Shared.Billing.Subscriptions.Events.SubscriptionPastDue;

namespace Kokenz.Web.Modules.Billing.App.Subscriptions.Events;

public sealed class SubscriptionPastDue(IOutboxQueue outbox) : IEventHandler<DomainSubscriptionPastDue>
{
    public Task Handle(DomainSubscriptionPastDue domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedSubscriptionPastDue(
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
