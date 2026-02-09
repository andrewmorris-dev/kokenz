using Stripe;
using Stripe.Checkout;

namespace Kokenz.Web.Modules.Billing.Services.Providers.Stripe;

/// <summary>
/// Abstraction over Stripe checkout/customer operations, allowing a test stub in non-production environments.
/// </summary>
public interface IStripeCheckoutClient
{
    /// <summary>
    /// Creates a Stripe Checkout session.
    /// </summary>
    Task<Session> CreateSessionAsync(
        SessionCreateOptions options,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves an existing Stripe Checkout session.
    /// </summary>
    Task<Session> GetSessionAsync(
        string sessionId,
        SessionGetOptions? options = null,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a Stripe customer.
    /// </summary>
    Task<Customer> CreateCustomerAsync(
        CustomerCreateOptions options,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default);
}
