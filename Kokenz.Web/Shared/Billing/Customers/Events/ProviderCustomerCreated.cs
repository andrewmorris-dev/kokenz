using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Customers.Events;

[OutboxEvent("billing.provider-customers.created")]
public sealed record ProviderCustomerCreated(
    Guid CustomerId,
    Guid UserId,
    string Provider,
    string ProviderCustomerId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
