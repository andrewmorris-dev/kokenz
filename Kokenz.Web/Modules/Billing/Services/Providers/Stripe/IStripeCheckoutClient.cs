using Stripe;
using Stripe.Checkout;

namespace Kokenz.Web.Modules.Billing.Services.Providers.Stripe;

public interface IStripeCheckoutClient
{
    Task<Session> CreateSessionAsync(
        SessionCreateOptions options,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default);

    Task<Session> GetSessionAsync(
        string sessionId,
        SessionGetOptions? options = null,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default);

    Task<Customer> CreateCustomerAsync(
        CustomerCreateOptions options,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default);
}
