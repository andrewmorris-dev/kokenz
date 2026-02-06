using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Kokenz.Shared.Profiles;
using Kokenz.Shared.Services;

namespace Kokenz.Shared.Profiles.Api;

public sealed class HttpProfileApi(HttpClient httpClient, IAccessTokenProvider tokenProvider) : IProfileApi
{
    private const string ProfilesEndpoint = "/api/auth/profiles";
    private const string CreateParentEndpoint = "/api/auth/profiles/parent";
    private const string CreateChildEndpoint = "/api/auth/profiles/children";

    public async Task<ProfileApiListResult> GetProfilesAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ProfilesEndpoint);
        await ApplyAccessTokenAsync(request, cancellationToken);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await ProfileApiException.FromResponseAsync(response, cancellationToken);
        }

        var result = await response.Content.ReadFromJsonAsync<GetProfilesResponse>(cancellationToken: cancellationToken)
                     ?? throw new InvalidOperationException("Profile list response was empty.");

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

        return new ProfileApiListResult(profiles, result.ActiveProfileId);
    }

    public async Task<ProfileApiCreateResult> CreateProfileAsync(CreateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var endpoint = request.Type == ProfileType.Parent
            ? CreateParentEndpoint
            : CreateChildEndpoint;

        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(new CreateProfileRequestPayload(request.Name))
        };

        await ApplyAccessTokenAsync(message, cancellationToken);

        using var response = await httpClient.SendAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw await ProfileApiException.FromResponseAsync(response, cancellationToken);
        }

        if (request.Type == ProfileType.Parent)
        {
            var parent = await response.Content.ReadFromJsonAsync<CreateParentResponse>(cancellationToken: cancellationToken)
                         ?? throw new InvalidOperationException("Create parent profile response was empty.");
            return new ProfileApiCreateResult(parent.ProfileId, parent.Created);
        }

        var child = await response.Content.ReadFromJsonAsync<CreateChildResponse>(cancellationToken: cancellationToken)
                    ?? throw new InvalidOperationException("Create child profile response was empty.");
        return new ProfileApiCreateResult(child.ProfileId, true);
    }

    private async Task ApplyAccessTokenAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await tokenProvider.GetAccessTokenAsync(cancellationToken);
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

public sealed class ProfileApiException : Exception
{
    public HttpStatusCode StatusCode { get; }

    private ProfileApiException(HttpStatusCode statusCode, string message)
        : base(message)
    {
        StatusCode = statusCode;
    }

    public static async Task<ProfileApiException> FromResponseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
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

        return new ProfileApiException(response.StatusCode, message);
    }
}
