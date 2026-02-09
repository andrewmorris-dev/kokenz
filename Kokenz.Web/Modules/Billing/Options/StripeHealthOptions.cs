namespace Kokenz.Web.Modules.Billing.Options;

/// <summary>
/// Describes how Stripe health checks should be performed.
/// </summary>
public enum StripeHealthMode
{
    /// <summary>
    /// Only validates configuration is present; does not call Stripe.
    /// </summary>
    ConfigOnly,
    /// <summary>
    /// Performs a lightweight call to Stripe to validate connectivity and credentials.
    /// </summary>
    Ping
}

/// <summary>
/// Options for the Stripe health check.
/// </summary>
public sealed class StripeHealthOptions
{
    /// <summary>
    /// Configuration section name (<c>Billing:Stripe:Health</c>).
    /// </summary>
    public const string SectionName = "Billing:Stripe:Health";

    /// <summary>
    /// Whether Stripe health checks are enabled.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// How to evaluate health (configuration-only vs live ping).
    /// </summary>
    public StripeHealthMode Mode { get; init; } = StripeHealthMode.ConfigOnly;

    /// <summary>
    /// Cache duration for health results, in seconds.
    /// </summary>
    public int CacheSeconds { get; init; } = 300;
}
