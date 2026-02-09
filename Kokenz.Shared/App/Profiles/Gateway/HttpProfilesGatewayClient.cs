using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Profiles;
using Kokenz.Shared.Results;
using Kokenz.Shared.Services;

namespace Kokenz.Shared.Profiles.Gateway;

internal sealed class HttpProfilesGatewayClient : IProfilesGatewayClient
{
    private readonly HttpClient _httpClient;
    private readonly IAccessTokenProvider _tokenProvider;

    // Keep the constructor public so DI can instantiate this internal type.
    public HttpProfilesGatewayClient(HttpClient httpClient, IAccessTokenProvider tokenProvider)
    {
        _httpClient = httpClient;
        _tokenProvider = tokenProvider;
    }

    private const string ProfilesEndpoint = "/api/gateway/profiles";
    private const string CreateParentEndpoint = "/api/gateway/profiles/parent";
    private const string CreateChildEndpoint = "/api/gateway/profiles/children";

    public async Task<ProfilesGatewayListResult> GetProfilesAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ProfilesEndpoint);
        await ApplyAccessTokenAsync(request, cancellationToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        Result<GetProfilesResponse>? payload = null;
        try
        {
            payload = await response.Content.ReadFromJsonAsync<Result<GetProfilesResponse>>(cancellationToken: cancellationToken);
        }
        catch
        {
            // Fall back to ProfilesGatewayClientException.FromResponseAsync below.
        }

        if (payload is null)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw await ProfilesGatewayClientException.FromResponseAsync(response, cancellationToken);
            }

            throw new InvalidOperationException("Profile list response was empty.");
        }

        if (!payload.IsSuccess || payload.Value is null)
        {
            if (payload.Problem is { } problem)
            {
                throw ProfilesGatewayClientException.FromResultProblem(problem);
            }

            throw await ProfilesGatewayClientException.FromResponseAsync(response, cancellationToken);
        }

        var result = payload.Value;

        var now = DateTimeOffset.UtcNow;
        var profiles = new List<ProfileSummary>(result.Profiles.Count);
        foreach (var profile in result.Profiles)
        {
            profiles.Add(new ProfileSummary(
                profile.Id,
                profile.Name,
                ProfileTypeExtensions.FromApi(profile.Type),
                profile.IsActive,
                profile.RequiresPin,
                profile.IsPinLocked,
                SyncStatus.Synced,
                now));
        }

        return new ProfilesGatewayListResult(profiles, result.ActiveProfileId);
    }

    public async Task<ProfilesGatewayCreateResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var endpoint = request.Type == ProfileType.Parent
            ? CreateParentEndpoint
            : CreateChildEndpoint;

        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(new CreateProfileRequestPayload(request.Name))
        };

        await ApplyAccessTokenAsync(message, cancellationToken);

        using var response = await _httpClient.SendAsync(message, cancellationToken);
        if (request.Type == ProfileType.Parent)
        {
            Result<CreateParentResponse>? payload = null;
            try
            {
                payload = await response.Content.ReadFromJsonAsync<Result<CreateParentResponse>>(cancellationToken: cancellationToken);
            }
            catch
            {
                // Fall back to ProfilesGatewayClientException.FromResponseAsync below.
            }

            if (payload is null)
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw await ProfilesGatewayClientException.FromResponseAsync(response, cancellationToken);
                }

                throw new InvalidOperationException("Create parent profile response was empty.");
            }

            if (!payload.IsSuccess || payload.Value is null)
            {
                if (payload.Problem is { } problem)
                {
                    throw ProfilesGatewayClientException.FromResultProblem(problem);
                }

                throw await ProfilesGatewayClientException.FromResponseAsync(response, cancellationToken);
            }

            return new ProfilesGatewayCreateResult(payload.Value.ProfileId, payload.Value.Created);
        }

        Result<CreateChildResponse>? childPayload = null;
        try
        {
            childPayload = await response.Content.ReadFromJsonAsync<Result<CreateChildResponse>>(cancellationToken: cancellationToken);
        }
        catch
        {
            // Fall back to ProfilesGatewayClientException.FromResponseAsync below.
        }

        if (childPayload is null)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw await ProfilesGatewayClientException.FromResponseAsync(response, cancellationToken);
            }

            throw new InvalidOperationException("Create child profile response was empty.");
        }

        if (!childPayload.IsSuccess || childPayload.Value is null)
        {
            if (childPayload.Problem is { } problem)
            {
                throw ProfilesGatewayClientException.FromResultProblem(problem);
            }

            throw await ProfilesGatewayClientException.FromResponseAsync(response, cancellationToken);
        }

        return new ProfilesGatewayCreateResult(childPayload.Value.ProfileId, true);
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

    private sealed record GetProfilesResponse(IReadOnlyCollection<ProfileSummaryResponse> Profiles, Guid? ActiveProfileId);

    private sealed record ProfileSummaryResponse(
        Guid Id,
        string Name,
        string Type,
        bool IsActive,
        bool RequiresPin,
        bool IsPinLocked);

    private sealed record CreateProfileRequestPayload(string Name);

    private sealed record CreateParentResponse(Guid ProfileId, bool Created);

    private sealed record CreateChildResponse(Guid ProfileId);
}

internal sealed class ProfilesGatewayClientException : Exception
{
    public HttpStatusCode StatusCode { get; }

    private ProfilesGatewayClientException(HttpStatusCode statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public static ProfilesGatewayClientException FromResultProblem(ResultProblem problem)
    {
        var status = Enum.IsDefined(typeof(HttpStatusCode), problem.StatusCode)
            ? (HttpStatusCode)problem.StatusCode
            : HttpStatusCode.InternalServerError;

        var message = string.IsNullOrWhiteSpace(problem.Detail)
            ? problem.Title
            : $"{problem.Title} {problem.Detail}";

        return new ProfilesGatewayClientException(status, message);
    }

    public static async Task<ProfilesGatewayClientException> FromResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var message = $"Profile API call failed with status {(int)response.StatusCode}.";
        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!string.IsNullOrWhiteSpace(body))
            {
                message = body.Trim();
            }
        }
        catch
        {
            // Ignore body parse issues.
        }

        return new ProfilesGatewayClientException(response.StatusCode, message);
    }
}
