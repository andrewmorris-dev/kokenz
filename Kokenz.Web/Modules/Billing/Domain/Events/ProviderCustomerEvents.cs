using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

/// <summary>
/// Domain event raised when a payment-provider customer mapping is created for a user.
/// </summary>
public sealed record ProviderCustomerCreated(
    Guid CustomerId,
    Guid UserId,
    PaymentProvider Provider,
    string ProviderCustomerId) : Event;
