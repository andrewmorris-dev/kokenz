using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainSubscriptionPlanChanged = Kokenz.Web.Modules.Billing.Domain.Events.SubscriptionPlanChanged;
using SharedSubscriptionPlanChanged = Kokenz.Web.Shared.Billing.Subscriptions.Events.SubscriptionPlanChanged;

namespace Kokenz.Web.Modules.Billing.App.Subscriptions.Events;

public sealed class SubscriptionPlanChanged(IOutboxQueue outbox) : IEventHandler<DomainSubscriptionPlanChanged>
{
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
