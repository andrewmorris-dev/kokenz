using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainEntitlementRevoked = Kokenz.Web.Modules.Billing.Domain.Events.EntitlementRevoked;
using SharedEntitlementRevoked = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementRevoked;

namespace Kokenz.Web.Modules.Billing.App.Entitlements.Events;

/// <summary>
/// Publishes an outbox integration event when an entitlement is revoked.
/// </summary>
public sealed class EntitlementRevoked(IOutboxQueue outbox) : IEventHandler<DomainEntitlementRevoked>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainEntitlementRevoked domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedEntitlementRevoked(
            domainEvent.EntitlementId,
            domainEvent.UserId,
            domainEvent.PlanId,
            domainEvent.Status.ToString().ToLowerInvariant(),
            domainEvent.SourceProvider.ToString().ToLowerInvariant(),
            domainEvent.SourceId,
            domainEvent.EffectiveOn,
            domainEvent.ExpiresOn,
            domainEvent.IsLifetime,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
