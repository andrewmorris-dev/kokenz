using System.Net;
using System.Net.Http.Json;
using Kokenz.Shared.Results;

namespace Kokenz.Web.Client.Services;

internal sealed class SignupCheckoutClient(HttpClient httpClient) : ISignupCheckoutService
{
    private const string CheckoutEndpoint = "/api/gateway/checkout/session";

    public async Task<Result<CheckoutRedirect>> CreateSessionAsync(
        CreateSignupCheckoutCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        using var response = await httpClient.PostAsJsonAsync(CheckoutEndpoint, command, cancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<Result<CheckoutRedirect>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Checkout failed.",
            "Checkout session response was empty.",
            (int)statusCode);

        return Result<CheckoutRedirect>.Failure(problem);
    }

    public async Task<Result<CheckoutSessionDetails>> GetSessionAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        using var response = await httpClient.GetAsync($"{CheckoutEndpoint}/{Uri.EscapeDataString(sessionId)}", cancellationToken);
        var payload = await response.Content.ReadFromJsonAsync<Result<CheckoutSessionDetails>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Checkout lookup failed.",
            "Checkout session response was empty.",
            (int)statusCode);

        return Result<CheckoutSessionDetails>.Failure(problem);
    }
}
