using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainEntitlementRevoked = Kokenz.Web.Modules.Billing.Domain.Events.EntitlementRevoked;
using SharedEntitlementRevoked = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementRevoked;

namespace Kokenz.Web.Modules.Billing.App.Entitlements.Events;

public sealed class EntitlementRevoked(IOutboxQueue outbox) : IEventHandler<DomainEntitlementRevoked>
{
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
