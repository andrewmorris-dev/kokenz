using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Billing.Customers.Events;

/// <summary>
/// Outbox integration event published when a payment-provider customer is created for a user.
/// </summary>
/// <param name="CustomerId">The internal provider-customer record id.</param>
/// <param name="UserId">The user id the provider customer belongs to.</param>
/// <param name="Provider">The payment provider (for example stripe).</param>
/// <param name="ProviderCustomerId">The provider-specific customer id.</param>
/// <param name="OccurredOn">When the provider customer was created (UTC).</param>
[OutboxEvent("billing.provider-customers.created")]
public sealed record ProviderCustomerCreated(
    Guid CustomerId,
    Guid UserId,
    string Provider,
    string ProviderCustomerId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
