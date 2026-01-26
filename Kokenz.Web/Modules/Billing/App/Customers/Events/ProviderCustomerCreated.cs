using Kokenz.Web.Platform.Core.Eventing;
using Kokenz.Web.Platform.Core.Outbox;
using DomainProviderCustomerCreated = Kokenz.Web.Modules.Billing.Domain.Events.ProviderCustomerCreated;
using SharedProviderCustomerCreated = Kokenz.Web.Shared.Billing.Customers.Events.ProviderCustomerCreated;

namespace Kokenz.Web.Modules.Billing.App.Customers.Events;

public sealed class ProviderCustomerCreated(IOutboxQueue outbox) : IEventHandler<DomainProviderCustomerCreated>
{
    public Task Handle(DomainProviderCustomerCreated domainEvent, CancellationToken cancellationToken)
    {
        var integrationEvent = new SharedProviderCustomerCreated(
            domainEvent.CustomerId,
            domainEvent.UserId,
            domainEvent.Provider.ToString().ToLowerInvariant(),
            domainEvent.ProviderCustomerId,
            domainEvent.DateOccurred);

        outbox.Enqueue(integrationEvent, domainEvent.EventId.ToString("N"));
        return Task.CompletedTask;
    }
}
