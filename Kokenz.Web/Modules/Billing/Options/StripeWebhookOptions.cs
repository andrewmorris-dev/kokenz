namespace Kokenz.Web.Modules.Billing.Options;

public sealed class StripeWebhookOptions
{
    public const string SectionName = "Billing:Stripe";
    public const int DefaultToleranceSeconds = 300;

    public string SecretKey { get; init; } = string.Empty;

    public string WebhookSecret { get; init; } = string.Empty;

    public int ToleranceSeconds { get; init; } = DefaultToleranceSeconds;

    public string LookupKeyPrefix { get; init; } = string.Empty;

    public bool LookupKeyIncludeCurrency { get; init; }

    public bool LookupKeyIncludeAmount { get; init; }

    public bool SyncPriceActiveState { get; init; } = true;

    public bool ReuseInactivePrices { get; init; }
}
