using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainEntitlementActivated = Kokenz.Web.Modules.Billing.Domain.Events.EntitlementActivated;
using SharedEntitlementActivated = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementActivated;

namespace Kokenz.Web.Modules.Billing.App.Entitlements.Events;

/// <summary>
/// Publishes an outbox integration event when an entitlement becomes active.
/// </summary>
public sealed class EntitlementActivated(IOutboxQueue outbox) : IEventHandler<DomainEntitlementActivated>
{
    /// <summary>
    /// Enqueues the corresponding shared integration event for downstream processing.
    /// </summary>
    public Task Handle(DomainEntitlementActivated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedEntitlementActivated(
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
