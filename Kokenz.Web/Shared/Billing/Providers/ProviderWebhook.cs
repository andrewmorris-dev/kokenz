namespace Kokenz.Web.Shared.Billing.Providers;

public class ProviderWebhook
{
    public sealed record Request(
        string Provider,
        string Payload,
        IReadOnlyDictionary<string, string> Headers);

    public sealed record Response(string Status);
}
