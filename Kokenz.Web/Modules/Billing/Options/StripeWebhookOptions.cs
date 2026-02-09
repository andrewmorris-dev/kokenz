namespace Kokenz.Web.Modules.Billing.Options;

/// <summary>
/// Options for Stripe integration (API access, webhook verification, and catalog sync behavior).
/// </summary>
public sealed class StripeWebhookOptions
{
    /// <summary>
    /// Configuration section name (<c>Billing:Stripe</c>).
    /// </summary>
    public const string SectionName = "Billing:Stripe";

    /// <summary>
    /// Default tolerance window for webhook signature timestamps, in seconds.
    /// </summary>
    public const int DefaultToleranceSeconds = 300;

    /// <summary>
    /// Stripe secret key used for server-to-server API calls.
    /// </summary>
    public string SecretKey { get; init; } = string.Empty;

    /// <summary>
    /// Stripe webhook signing secret used to verify incoming webhook payloads.
    /// </summary>
    public string WebhookSecret { get; init; } = string.Empty;

    /// <summary>
    /// Allowed clock skew for webhook signature timestamps, in seconds.
    /// </summary>
    public int ToleranceSeconds { get; init; } = DefaultToleranceSeconds;

    /// <summary>
    /// Prefix used when generating Stripe lookup keys for prices.
    /// </summary>
    public string LookupKeyPrefix { get; init; } = string.Empty;

    /// <summary>
    /// Whether generated lookup keys should include currency.
    /// </summary>
    public bool LookupKeyIncludeCurrency { get; init; }

    /// <summary>
    /// Whether generated lookup keys should include amount.
    /// </summary>
    public bool LookupKeyIncludeAmount { get; init; }

    /// <summary>
    /// Whether to synchronize local plan price activation/deactivation to Stripe price active state.
    /// </summary>
    public bool SyncPriceActiveState { get; init; } = true;

    /// <summary>
    /// Whether catalog sync is allowed to reuse previously created but inactive Stripe prices.
    /// </summary>
    public bool ReuseInactivePrices { get; init; }
}
