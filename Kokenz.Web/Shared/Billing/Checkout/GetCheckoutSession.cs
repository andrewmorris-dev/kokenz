namespace Kokenz.Web.Shared.Billing.Checkout;

/// <summary>
/// Defines the shared request/response contract for retrieving a checkout session from the payment provider.
/// </summary>
public class GetCheckoutSession
{
    /// <summary>
    /// Request to retrieve a checkout session by provider session id.
    /// </summary>
    /// <param name="SessionId">The provider session id.</param>
    public sealed record Request(string SessionId);

    /// <summary>
    /// Checkout session details returned from the payment provider.
    /// </summary>
    /// <param name="SessionId">The provider session id.</param>
    /// <param name="Status">The session status (provider-specific).</param>
    /// <param name="PaymentStatus">The payment status (provider-specific).</param>
    /// <param name="Mode">The checkout mode (for example subscription vs payment).</param>
    /// <param name="CustomerId">The provider customer id when available.</param>
    /// <param name="SubscriptionId">The provider subscription id when applicable.</param>
    /// <param name="PaymentIntentId">The provider payment intent id when applicable.</param>
    /// <param name="Currency">The currency code when available.</param>
    /// <param name="AmountTotal">The total amount for the session when available.</param>
    /// <param name="Metadata">Provider metadata key/value pairs when available.</param>
    public sealed record Response(
        string SessionId,
        string Status,
        string PaymentStatus,
        string Mode,
        string? CustomerId,
        string? SubscriptionId,
        string? PaymentIntentId,
        string? Currency,
        long? AmountTotal,
        IReadOnlyDictionary<string, string>? Metadata);
}
