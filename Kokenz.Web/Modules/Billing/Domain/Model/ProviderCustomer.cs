using Kokenz.Web.Modules.Billing.Domain.Events;
using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Billing.Domain.Model;

/// <summary>
/// Maps an internal user id to a payment-provider customer identifier.
/// </summary>
/// <remarks>
/// Providers often require a customer object before creating subscriptions or checkout sessions. This entity stores
/// that mapping for reuse.
/// </remarks>
public sealed class ProviderCustomer : EntityWithAudit<Guid>
{
    public Guid UserId { get; private set; }
    public PaymentProvider Provider { get; private set; }
    public string ProviderCustomerId { get; private set; } = string.Empty;

    /// <summary>
    /// Creates a new provider customer mapping and emits a <see cref="ProviderCustomerCreated"/> domain event.
    /// </summary>
    public static ProviderCustomer Create(Guid userId, PaymentProvider provider, string providerCustomerId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (provider == PaymentProvider.None)
        {
            throw new ArgumentException("Provider is required.", nameof(provider));
        }

        if (string.IsNullOrWhiteSpace(providerCustomerId))
        {
            throw new ArgumentException("Provider customer id is required.", nameof(providerCustomerId));
        }

        if (providerCustomerId.Length > Rules.ProviderIdMaxLength)
        {
            throw new ArgumentException($"Provider customer id cannot exceed {Rules.ProviderIdMaxLength} characters.", nameof(providerCustomerId));
        }

        var customer = new ProviderCustomer
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Provider = provider,
            ProviderCustomerId = providerCustomerId.Trim()
        };

        customer.AddEvent(new ProviderCustomerCreated(
            customer.Id,
            customer.UserId,
            customer.Provider,
            customer.ProviderCustomerId));

        return customer;
    }

    /// <summary>
    /// Validation limits for provider customer fields.
    /// </summary>
    public static class Rules
    {
        public const int ProviderIdMaxLength = 128;
    }
}
