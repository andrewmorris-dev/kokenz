using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainSubscriptionTrialStarted = Kokenz.Web.Modules.Billing.Domain.Events.SubscriptionTrialStarted;
using SharedSubscriptionTrialStarted = Kokenz.Web.Shared.Billing.Subscriptions.Events.SubscriptionTrialStarted;

namespace Kokenz.Web.Modules.Billing.App.Subscriptions.Events;

public sealed class SubscriptionTrialStarted(IOutboxQueue outbox) : IEventHandler<DomainSubscriptionTrialStarted>
{
    public Task Handle(DomainSubscriptionTrialStarted domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedSubscriptionTrialStarted(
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
