using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainEntitlementTrialStarted = Kokenz.Web.Modules.Billing.Domain.Events.EntitlementTrialStarted;
using SharedEntitlementTrialStarted = Kokenz.Web.Shared.Billing.Entitlements.Events.EntitlementTrialStarted;

namespace Kokenz.Web.Modules.Billing.App.Entitlements.Events;

public sealed class EntitlementTrialStarted(IOutboxQueue outbox) : IEventHandler<DomainEntitlementTrialStarted>
{
    public Task Handle(DomainEntitlementTrialStarted domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedEntitlementTrialStarted(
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
