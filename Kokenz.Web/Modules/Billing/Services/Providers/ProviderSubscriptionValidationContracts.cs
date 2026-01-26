using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Services.Providers;

public sealed record ProviderSubscriptionValidationRequest(
    PaymentProvider Provider,
    string Payload,
    string? ProductId,
    string? BundleId,
    string? PackageName,
    string? Environment,
    IReadOnlyDictionary<string, string>? Metadata);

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

public interface IPaymentProviderSubscriptionValidator
{
    PaymentProvider Provider { get; }

    Task<ProviderSubscriptionValidationResult> ValidateAsync(
        ProviderSubscriptionValidationRequest request,
        CancellationToken cancellationToken);
}
