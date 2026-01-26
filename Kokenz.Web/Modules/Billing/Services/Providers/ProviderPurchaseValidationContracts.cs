using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Services.Providers;

public sealed record ProviderPurchaseValidationRequest(
    PaymentProvider Provider,
    string Payload,
    string? ProductId,
    string? BundleId,
    string? PackageName,
    string? Environment,
    IReadOnlyDictionary<string, string>? Metadata);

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

public interface IPaymentProviderPurchaseValidator
{
    PaymentProvider Provider { get; }

    Task<ProviderPurchaseValidationResult> ValidateAsync(
        ProviderPurchaseValidationRequest request,
        CancellationToken cancellationToken);
}
