using System.Net;
using System.Net.Http.Json;
using Kokenz.Shared.Results;
using Kokenz.Web.Client.Models.Pricing;

namespace Kokenz.Web.Client.Services;

internal sealed class PricingPageService(HttpClient httpClient) : IPricingPageService
{
    private const string PricingEndpoint = "/api/gateway/pricing";

    public async Task<Result<PricingPageModel>> Get(string? channel = null, CancellationToken cancellationToken = default)
    {
        var endpoint = string.IsNullOrWhiteSpace(channel)
            ? PricingEndpoint
            : $"{PricingEndpoint}?channel={Uri.EscapeDataString(channel)}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<PricingPageModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load pricing.",
            "Pricing page response was empty.",
            (int)statusCode);

        return Result<PricingPageModel>.Failure(problem);
    }
}
