using System.Collections.Concurrent;
using Stripe;
using Stripe.Checkout;

namespace Kokenz.Web.Modules.Billing.Services.Providers.Stripe;

/// <summary>
/// In-memory test stub for <see cref="IStripeCheckoutClient"/> used when Stripe API calls are disabled.
/// </summary>
/// <remarks>
/// Generates synthetic session/customer ids and stores created sessions in memory so they can be retrieved later in
/// the same process.
/// </remarks>
internal sealed class TestStripeCheckoutClient : IStripeCheckoutClient
{
    private readonly ConcurrentDictionary<string, Session> _sessions = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public Task<Session> CreateSessionAsync(
        SessionCreateOptions options,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var sessionId = $"cs_test_{Guid.NewGuid():N}";
        var url = BuildSuccessUrl(options.SuccessUrl, sessionId);
        var session = new Session
        {
            Id = sessionId,
            Url = url,
            CustomerId = options.Customer,
            Status = "complete",
            PaymentStatus = "paid",
            Mode = options.Mode ?? "subscription",
            SubscriptionId = options.Mode == "subscription" ? $"sub_test_{sessionId}" : null
        };

        if (options.Metadata is not null)
        {
            session.Metadata = new Dictionary<string, string>(options.Metadata);
        }

        _sessions[sessionId] = session;
        return Task.FromResult(session);
    }

    /// <inheritdoc />
    public Task<Session> GetSessionAsync(
        string sessionId,
        SessionGetOptions? options = null,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        if (_sessions.TryGetValue(sessionId, out var session))
        {
            return Task.FromResult(session);
        }

        throw new InvalidOperationException($"Stripe test session '{sessionId}' was not found.");
    }

    /// <inheritdoc />
    public Task<Customer> CreateCustomerAsync(
        CustomerCreateOptions options,
        RequestOptions? requestOptions = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);

        var userId = ResolveUserId(options.Metadata);
        var customerId = string.IsNullOrWhiteSpace(userId)
            ? $"cus_test_{Guid.NewGuid():N}"
            : $"cus_test_{NormalizeId(userId)}";

        return Task.FromResult(new Customer
        {
            Id = customerId,
            Email = options.Email
        });
    }

    private static string? ResolveUserId(Dictionary<string, string>? metadata)
    {
        if (metadata is null)
        {
            return null;
        }

        return metadata.TryGetValue("user_id", out var value) ? value : null;
    }

    private static string NormalizeId(string value) => value.Replace("-", string.Empty);

    private static string BuildSuccessUrl(string? successUrl, string sessionId)
    {
        if (string.IsNullOrWhiteSpace(successUrl))
        {
            return $"/account/checkout/success?session_id={Uri.EscapeDataString(sessionId)}";
        }

        return successUrl.Replace("{CHECKOUT_SESSION_ID}", Uri.EscapeDataString(sessionId), StringComparison.Ordinal);
    }
}
