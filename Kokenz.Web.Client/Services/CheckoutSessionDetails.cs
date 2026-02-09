namespace Kokenz.Web.Client.Services;

public sealed record CheckoutSessionDetails(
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