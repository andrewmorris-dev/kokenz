using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Services.Providers;

public enum ProviderWebhookStatus
{
    Processed,
    Duplicate,
    Ignored,
    InvalidSignature,
    InvalidPayload,
    Failed
}

public sealed record ProviderWebhookRequest(
    PaymentProvider Provider,
    string Payload,
    IReadOnlyDictionary<string, string> Headers);

public sealed record ProviderWebhookResult(
    ProviderWebhookStatus Status,
    string? Message = null);

public interface IPaymentProviderWebhookHandler
{
    PaymentProvider Provider { get; }

    Task<ProviderWebhookResult> HandleAsync(ProviderWebhookRequest request, CancellationToken cancellationToken);
}
