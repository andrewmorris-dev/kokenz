namespace Kokenz.Web.Modules.Billing.Options;

public enum StripeHealthMode
{
    ConfigOnly,
    Ping
}

public sealed class StripeHealthOptions
{
    public const string SectionName = "Billing:Stripe:Health";

    public bool Enabled { get; init; }
    public StripeHealthMode Mode { get; init; } = StripeHealthMode.ConfigOnly;
    public int CacheSeconds { get; init; } = 300;
}
