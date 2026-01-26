using System.Net;
using System.Net.Http.Json;
using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Home;

namespace Kokenz.Web.Client.Services;

internal sealed class HomePageService(HttpClient httpClient) : IHomePageService
{
    private const string HomeEndpoint = "/api/gateway/home";

    public async Task<Result<HomePageModel>> Get(string? channel = null, CancellationToken cancellationToken = default)
    {
        var endpoint = string.IsNullOrWhiteSpace(channel)
            ? HomeEndpoint
            : $"{HomeEndpoint}?channel={Uri.EscapeDataString(channel)}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<HomePageModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load the home page.",
            "Home page response was empty.",
            (int)statusCode);

        return Result<HomePageModel>.Failure(problem);
    }
}
