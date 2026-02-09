using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kokenz.Shared.Results;

namespace Kokenz.Shared.App.Goals;

internal sealed class HttpGoalService(HttpClient httpClient) : IGoalService
{
    private const string GoalsEndpoint = "/api/gateway/goals";

    public async Task<Result<GoalCreateResponse>> Create(
        string name,
        GoalImageUpload? image,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(name ?? string.Empty), "name");

        if (image is not null)
        {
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

