using Kokenz.Web.Modules.Billing.Options;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace Kokenz.Web.Modules.Billing.Services.Providers.Stripe;

/// <summary>
/// Production Stripe client implementation backed by Stripe.NET and the configured secret key.
/// </summary>
/// <remarks>
/// This is intentionally a thin wrapper so the rest of the Billing module can depend on <see cref="IStripeCheckoutClient"/>
/// and swap in a deterministic test stub when needed.
/// </remarks>
public sealed class StripeCheckoutClient(IOptions<StripeWebhookOptions> optionsAccessor) : IStripeCheckoutClient
{
    private readonly StripeWebhookOptions _options = optionsAccessor?.Value ?? new StripeWebhookOptions();

    /// <inheritdoc />
    public Task<Session> CreateSessionAsync(
        SessionCreateOptions options,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var service = new SessionService(CreateClient());
        return service.CreateAsync(options, requestOptions, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Session> GetSessionAsync(
        string sessionId,
        SessionGetOptions? options = null,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        var service = new SessionService(CreateClient());
        return service.GetAsync(sessionId, options, requestOptions, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Customer> CreateCustomerAsync(
        CustomerCreateOptions options,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var service = new CustomerService(CreateClient());
        return service.CreateAsync(options, requestOptions, cancellationToken);
    }

    private StripeClient CreateClient()
    {
        if (string.IsNullOrWhiteSpace(_options.SecretKey))
        {
            throw new InvalidOperationException("Billing:Stripe:SecretKey is not configured.");
        }

        return new StripeClient(_options.SecretKey);
    }
}
