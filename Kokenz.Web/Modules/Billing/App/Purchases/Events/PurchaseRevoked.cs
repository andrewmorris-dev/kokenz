using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainPurchaseRevoked = Kokenz.Web.Modules.Billing.Domain.Events.PurchaseRevoked;
using SharedPurchaseRevoked = Kokenz.Web.Shared.Billing.Purchases.Events.PurchaseRevoked;

namespace Kokenz.Web.Modules.Billing.App.Purchases.Events;

/// <summary>
/// Publishes an outbox integration event when a purchase is revoked.
/// </summary>
public sealed class PurchaseRevoked(IOutboxQueue outbox) : IEventHandler<DomainPurchaseRevoked>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainPurchaseRevoked domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedPurchaseRevoked(
            domainEvent.PurchaseId,
            domainEvent.RevokedOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
