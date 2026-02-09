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