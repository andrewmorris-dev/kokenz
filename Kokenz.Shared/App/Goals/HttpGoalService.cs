using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kokenz.Shared.Results;

namespace Kokenz.Shared.App.Goals;

/// <summary>
/// HTTP transport implementation of <see cref="IGoalService"/>.
/// </summary>
/// <remarks>
/// This implementation calls the Gateway BFF endpoints and expects <see cref="Result{T}"/> envelope responses.
/// </remarks>
internal sealed class HttpGoalService(HttpClient httpClient) : IGoalService
{
    private const string GoalsEndpoint = "/api/gateway/goals";

    /// <summary>
    /// Creates a goal by posting multipart form data to the Gateway endpoint.
    /// </summary>
    public async Task<Result<GoalCreateResponse>> Create(
        string name,
        int tokenCost,
        bool redemptionRequiresApproval,
        GoalImageUpload? image,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(name ?? string.Empty), "name");
        content.Add(new StringContent(tokenCost.ToString(CultureInfo.InvariantCulture)), "tokenCost");
        content.Add(new StringContent(redemptionRequiresApproval ? "true" : "false"), "redemptionRequiresApproval");

        if (image is not null)
        {
            // Why: the content stream may have been read by prior validation and must be rewound for HTTP upload.
            if (image.Content.CanSeek)
            {
                image.Content.Position = 0;
            }

            var contentType = string.IsNullOrWhiteSpace(image.ContentType)
                ? "application/octet-stream"
                : image.ContentType;

            var streamContent = new StreamContent(image.Content);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            content.Add(streamContent, "image", image.FileName);
        }

        using var response = await httpClient.PostAsync(GoalsEndpoint, content, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<GoalCreateResponse>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to create the goal.",
            "Goal create response was empty.",
            (int)statusCode);

        return Result<GoalCreateResponse>.Failure(problem);
    }

    /// <summary>
    /// Loads goals by calling the Gateway endpoint.
    /// </summary>
    public async Task<Result<GoalsPageModel>> Get(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(GoalsEndpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<GoalsPageModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load goals.",
            "Goals response was empty.",
            (int)statusCode);

        return Result<GoalsPageModel>.Failure(problem);
    }
}
