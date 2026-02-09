using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainEntitlementExpired = Kokenz.Web.Modules.Billing.Domain.Events.EntitlementExpired;
using SharedEntitlementExpired = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementExpired;

namespace Kokenz.Web.Modules.Billing.App.Entitlements.Events;

/// <summary>
/// Publishes an outbox integration event when an entitlement expires.
/// </summary>
public sealed class EntitlementExpired(IOutboxQueue outbox) : IEventHandler<DomainEntitlementExpired>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainEntitlementExpired domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedEntitlementExpired(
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
