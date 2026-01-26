using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPurchaseCompleted = Kokenz.Web.Modules.Billing.Domain.Events.PurchaseCompleted;
using SharedPurchaseCompleted = Kokenz.Web.Shared.Billing.Purchases.Events.PurchaseCompleted;

namespace Kokenz.Web.Modules.Billing.App.Purchases.Events;

public sealed class PurchaseCompleted(IOutboxQueue outbox) : IEventHandler<DomainPurchaseCompleted>
{
    public Task Handle(DomainPurchaseCompleted domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPurchaseCompleted(
            domainEvent.PurchaseId,
            domainEvent.UserId,
            domainEvent.PlanId,
            domainEvent.Provider.ToString().ToLowerInvariant(),
            domainEvent.ProviderPurchaseId,
            domainEvent.PurchasedOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
