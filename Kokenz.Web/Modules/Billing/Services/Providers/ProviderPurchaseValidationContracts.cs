using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Services.Providers;

/// <summary>
/// Provider-agnostic request for validating a one-time purchase receipt/token.
/// </summary>
/// <param name="Provider">The payment provider.</param>
/// <param name="Payload">The raw provider payload (receipt/token).</param>
/// <param name="ProductId">Optional product identifier.</param>
/// <param name="BundleId">Optional app bundle identifier (iOS).</param>
/// <param name="PackageName">Optional app package name (Android).</param>
/// <param name="Environment">Optional provider environment (for example sandbox vs production).</param>
/// <param name="Metadata">Optional metadata used by validators.</param>
public sealed record ProviderPurchaseValidationRequest(
    PaymentProvider Provider,
    string Payload,
    string? ProductId,
    string? BundleId,
    string? PackageName,
    string? Environment,
    IReadOnlyDictionary<string, string>? Metadata);

/// <summary>
/// Result of validating a purchase receipt/token with a provider.
/// </summary>
/// <param name="IsValid">Whether the provider considers the purchase valid.</param>
/// <param name="ProviderPurchaseId">The provider purchase/transaction id when available.</param>
/// <param name="ProviderSubscriptionId">The provider subscription id when the purchase is tied to a subscription.</param>
/// <param name="ProviderProductId">The provider product id when available.</param>
/// <param name="PurchasedOn">When the purchase occurred (UTC) when available.</param>
/// <param name="ExpiresOn">When access expires (UTC) when applicable.</param>
/// <param name="IsCanceled">Whether the purchase/subscription has been canceled.</param>
/// <param name="RawPayload">Optional raw provider response for diagnostics.</param>
/// <param name="Error">Optional error detail when validation fails.</param>
public sealed record ProviderPurchaseValidationResult(
    bool IsValid,
    string? ProviderPurchaseId,
    string? ProviderSubscriptionId,
    string? ProviderProductId,
    DateTimeOffset? PurchasedOn,
    DateTimeOffset? ExpiresOn,
    bool IsCanceled,
    string? RawPayload,
    string? Error);

/// <summary>
/// Validates provider-specific purchase receipts/tokens.
/// </summary>
public interface IPaymentProviderPurchaseValidator
{
    /// <summary>
    /// The provider validated by this implementation.
    /// </summary>
    PaymentProvider Provider { get; }

    /// <summary>
    /// Validates the provided payload with the provider.
    /// </summary>
    Task<ProviderPurchaseValidationResult> ValidateAsync(
        ProviderPurchaseValidationRequest request,
        CancellationToken cancellationToken);
}
