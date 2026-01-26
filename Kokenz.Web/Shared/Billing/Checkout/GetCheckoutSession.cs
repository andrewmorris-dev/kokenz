namespace Kokenz.Web.Shared.Billing.Checkout;

public class GetCheckoutSession
{
    public sealed record Request(string SessionId);

    public sealed record Response(
        string SessionId,
        string Status,
        string PaymentStatus,
        string Mode,
        string? CustomerId,
        string? SubscriptionId,
        string? PaymentIntentId,
        string? Currency,
        long? AmountTotal,
        IReadOnlyDictionary<string, string>? Metadata);
}
