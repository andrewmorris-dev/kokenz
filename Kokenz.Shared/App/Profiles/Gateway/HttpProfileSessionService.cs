using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Results;
using Kokenz.Shared.Services;

namespace Kokenz.Shared.Profiles.Gateway;

internal sealed class HttpProfileSessionService : IProfileSessionService
{
    private readonly HttpClient _httpClient;
    private readonly IAccessTokenProvider _tokenProvider;
    private readonly IDeviceSessionTokenStore _tokenStore;

    // Keep the constructor public so DI can instantiate this internal type.
    public HttpProfileSessionService(
        HttpClient httpClient,
        IAccessTokenProvider tokenProvider,
        IDeviceSessionTokenStore tokenStore)
    {
        _httpClient = httpClient;
        _tokenProvider = tokenProvider;
        _tokenStore = tokenStore;
    }

    private const string SelectEndpoint = "/api/gateway/profiles/select-app";
    private const string LockEndpoint = "/api/gateway/profiles/lock";
    private const string RequestResetEndpoint = "/api/gateway/profiles/parent/pin/reset";
    private const string ConfirmResetEndpoint = "/api/gateway/profiles/parent/pin/confirm";

    public async Task<Result<SelectProfileResult>> SelectProfileAsync(
        Guid profileId,
        string? pin = null,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, SelectEndpoint)
        {
            Content = JsonContent.Create(new SelectProfileRequest(profileId, pin))
        };

        await ApplyAccessTokenAsync(request, cancellationToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        Result<SelectProfileResult>? payload = null;

        try
        {
            payload = await response.Content.ReadFromJsonAsync<Result<SelectProfileResult>>(cancellationToken: cancellationToken);
        }
        catch
        {
            // Return a generic failure below.
        }

        payload ??= Result<SelectProfileResult>.Failure(new ResultProblem(
            "Profile selection failed.",
            "The server did not return a valid response.",
            (int)response.StatusCode,
            Code: ResultProblemCodes.InvalidResponse));

        if (payload.IsSuccess && payload.Value is { } selected && !string.IsNullOrWhiteSpace(selected.DeviceSessionToken))
        {
            await _tokenStore.SetAsync(selected.DeviceSessionToken, cancellationToken);
        }

        return payload;
    }

    public async Task<Result<LockProfileResult>> LockAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, LockEndpoint);
        await ApplyAccessTokenAsync(request, cancellationToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        Result<LockProfileResult>? payload = null;

        try
        {
            payload = await response.Content.ReadFromJsonAsync<Result<LockProfileResult>>(cancellationToken: cancellationToken);
        }
        catch
        {
            // Return a generic failure below.
        }

        return payload ?? Result<LockProfileResult>.Failure(new ResultProblem(
            "Lock failed.",
            "The server did not return a valid response.",
            (int)response.StatusCode,
            Code: ResultProblemCodes.InvalidResponse));
    }

    public async Task<Result<ParentPinResetRequestedResult>> RequestParentPinResetAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, RequestResetEndpoint)
        {
            Content = JsonContent.Create(new RequestParentPinResetRequest(email))
        };

        await ApplyAccessTokenAsync(request, cancellationToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        Result<ParentPinResetRequestedResult>? payload = null;

        try
        {
            payload = await response.Content.ReadFromJsonAsync<Result<ParentPinResetRequestedResult>>(cancellationToken: cancellationToken);
        }
        catch
        {
            // Return a generic failure below.
        }

        return payload ?? Result<ParentPinResetRequestedResult>.Failure(new ResultProblem(
            "PIN reset request failed.",
            "The server did not return a valid response.",
            (int)response.StatusCode,
            Code: ResultProblemCodes.InvalidResponse));
    }

    public async Task<Result<ParentPinResetConfirmedResult>> ConfirmParentPinResetAsync(
        string email,
        string token,
        string newPin,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, ConfirmResetEndpoint)
        {
            Content = JsonContent.Create(new ConfirmParentPinResetRequest(email, token, newPin))
        };

        await ApplyAccessTokenAsync(request, cancellationToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        Result<ParentPinResetConfirmedResult>? payload = null;

        try
        {
            payload = await response.Content.ReadFromJsonAsync<Result<ParentPinResetConfirmedResult>>(cancellationToken: cancellationToken);
        }
        catch
        {
            // Return a generic failure below.
        }

        return payload ?? Result<ParentPinResetConfirmedResult>.Failure(new ResultProblem(
            "PIN reset failed.",
            "The server did not return a valid response.",
            (int)response.StatusCode,
            Code: ResultProblemCodes.InvalidResponse));
    }

    private async Task ApplyAccessTokenAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _tokenProvider.GetAccessTokenAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(token))
        {
            return;
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private sealed record SelectProfileRequest(Guid ProfileId, string? Pin);

    private sealed record RequestParentPinResetRequest(string Email);

    private sealed record ConfirmParentPinResetRequest(string Email, string Token, string NewPin);
}
