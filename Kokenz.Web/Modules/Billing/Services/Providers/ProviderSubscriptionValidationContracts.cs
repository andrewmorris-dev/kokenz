using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Services.Providers;

/// <summary>
/// Provider-agnostic request for validating a subscription receipt/token.
/// </summary>
/// <param name="Provider">The payment provider.</param>
/// <param name="Payload">The raw provider payload (receipt/token).</param>
/// <param name="ProductId">Optional product identifier.</param>
/// <param name="BundleId">Optional app bundle identifier (iOS).</param>
/// <param name="PackageName">Optional app package name (Android).</param>
/// <param name="Environment">Optional provider environment (for example sandbox vs production).</param>
/// <param name="Metadata">Optional metadata used by validators.</param>
public sealed record ProviderSubscriptionValidationRequest(
    PaymentProvider Provider,
    string Payload,
    string? ProductId,
    string? BundleId,
    string? PackageName,
    string? Environment,
    IReadOnlyDictionary<string, string>? Metadata);

/// <summary>
/// Result of validating a subscription receipt/token with a provider.
/// </summary>
/// <param name="IsValid">Whether the provider considers the subscription valid.</param>
/// <param name="Status">Normalized subscription status when available.</param>
/// <param name="ProviderSubscriptionId">The provider subscription id when available.</param>
/// <param name="ProviderPurchaseId">The provider purchase/transaction id when available.</param>
/// <param name="ProviderProductId">The provider product id when available.</param>
/// <param name="CurrentPeriodStartsOn">Start of the current period (UTC) when available.</param>
/// <param name="CurrentPeriodEndsOn">End of the current period (UTC) when available.</param>
/// <param name="CanceledOn">When the subscription was canceled (UTC) when available.</param>
/// <param name="RawPayload">Optional raw provider response for diagnostics.</param>
/// <param name="Error">Optional error detail when validation fails.</param>
public sealed record ProviderSubscriptionValidationResult(
    bool IsValid,
    SubscriptionStatus? Status,
    string? ProviderSubscriptionId,
    string? ProviderPurchaseId,
    string? ProviderProductId,
    DateTimeOffset? CurrentPeriodStartsOn,
    DateTimeOffset? CurrentPeriodEndsOn,
    DateTimeOffset? CanceledOn,
    string? RawPayload,
    string? Error);

/// <summary>
/// Validates provider-specific subscription receipts/tokens.
/// </summary>
public interface IPaymentProviderSubscriptionValidator
{
    /// <summary>
    /// The provider validated by this implementation.
    /// </summary>
    PaymentProvider Provider { get; }

    /// <summary>
    /// Validates the provided payload with the provider.
    /// </summary>
    Task<ProviderSubscriptionValidationResult> ValidateAsync(
        ProviderSubscriptionValidationRequest request,
        CancellationToken cancellationToken);
}
