using Kokenz.Shared.Results;

namespace Kokenz.Web.Client.Services;

public interface ISignupCheckoutService
{
    Task<Result<CheckoutRedirect>> CreateSessionAsync(
        CreateSignupCheckoutCommand command,
        CancellationToken cancellationToken = default);

    Task<Result<CheckoutSessionDetails>> GetSessionAsync(
        string sessionId,
        CancellationToken cancellationToken = default);
}

public sealed record CreateSignupCheckoutCommand(
    Guid? SignupIntentId,
    string? Email,
    string? PlanKey,
    string? PlanInterval,
    Guid? PlanPriceId,
    string? ReturnUrl,
    string BaseUrl);

public sealed record CheckoutRedirect(string Url, string SessionId);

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
