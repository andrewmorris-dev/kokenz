namespace Kokenz.Web.Shared.Billing.Providers;

/// <summary>
/// Defines the shared request/response contract for receiving a payment-provider webhook callback.
/// </summary>
public class ProviderWebhook
{
    /// <summary>
    /// Request containing the raw provider payload and relevant request headers.
    /// </summary>
    /// <param name="Provider">The payment provider name (for example stripe).</param>
    /// <param name="Payload">The raw webhook body.</param>
    /// <param name="Headers">A case-insensitive set of request headers used for signature verification.</param>
    public sealed record Request(
        string Provider,
        string Payload,
        IReadOnlyDictionary<string, string> Headers);

    /// <summary>
    /// Response returned to the provider (or caller) indicating how the webhook was handled.
    /// </summary>
    /// <param name="Status">A short status string (for example processed, duplicate, ignored).</param>
    public sealed record Response(string Status);
}
