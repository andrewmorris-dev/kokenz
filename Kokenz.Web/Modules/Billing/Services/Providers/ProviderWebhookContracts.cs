using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Services.Providers;

/// <summary>
/// Describes how a provider webhook was handled.
/// </summary>
public enum ProviderWebhookStatus
{
    /// <summary>
    /// The webhook was processed successfully.
    /// </summary>
    Processed,
    /// <summary>
    /// The webhook was a duplicate of an event already processed (idempotent no-op).
    /// </summary>
    Duplicate,
    /// <summary>
    /// The webhook was accepted but intentionally ignored (unsupported or irrelevant event).
    /// </summary>
    Ignored,
    /// <summary>
    /// The webhook signature could not be validated.
    /// </summary>
    InvalidSignature,
    /// <summary>
    /// The webhook payload was malformed or missing required fields.
    /// </summary>
    InvalidPayload,
    /// <summary>
    /// The webhook failed due to an unexpected error.
    /// </summary>
    Failed
}

/// <summary>
/// Provider-agnostic webhook request containing raw payload and headers.
/// </summary>
/// <param name="Provider">The payment provider.</param>
/// <param name="Payload">The raw webhook body.</param>
/// <param name="Headers">The request headers used for signature verification.</param>
public sealed record ProviderWebhookRequest(
    PaymentProvider Provider,
    string Payload,
    IReadOnlyDictionary<string, string> Headers);

/// <summary>
/// Provider-agnostic webhook processing result.
/// </summary>
/// <param name="Status">The normalized handling status.</param>
/// <param name="Message">Optional human-readable details for logging/troubleshooting.</param>
public sealed record ProviderWebhookResult(
    ProviderWebhookStatus Status,
    string? Message = null);

/// <summary>
/// Handles provider webhook callbacks for a specific <see cref="PaymentProvider"/>.
/// </summary>
public interface IPaymentProviderWebhookHandler
{
    /// <summary>
    /// The provider handled by this implementation.
    /// </summary>
    PaymentProvider Provider { get; }

    /// <summary>
    /// Processes a webhook request and returns a normalized result.
    /// </summary>
    Task<ProviderWebhookResult> HandleAsync(ProviderWebhookRequest request, CancellationToken cancellationToken);
}
