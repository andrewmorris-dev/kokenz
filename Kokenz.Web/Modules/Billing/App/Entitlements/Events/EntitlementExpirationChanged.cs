using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainEntitlementExpirationChanged = Kokenz.Web.Modules.Billing.Domain.Events.EntitlementExpirationChanged;
using SharedEntitlementExpirationChanged = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementExpirationChanged;

namespace Kokenz.Web.Modules.Billing.App.Entitlements.Events;

/// <summary>
/// Publishes an outbox integration event when an entitlement's expiration date changes.
/// </summary>
public sealed class EntitlementExpirationChanged(IOutboxQueue outbox) : IEventHandler<DomainEntitlementExpirationChanged>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainEntitlementExpirationChanged domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedEntitlementExpirationChanged(
            domainEvent.EntitlementId,
            domainEvent.UserId,
            domainEvent.PlanId,
            domainEvent.Status.ToString().ToLowerInvariant(),
            domainEvent.ExpiresOn,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
