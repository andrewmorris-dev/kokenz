using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kokenz.Shared.Results;

namespace Kokenz.Web.Client.Services;

/// <summary>
/// HTTP transport implementation of <see cref="IGoalService"/> for Interactive WebAssembly.
/// </summary>
/// <remarks>
/// Posts multipart form data to the Gateway BFF endpoint and parses the <see cref="Result{T}"/> envelope response.
/// </remarks>
internal sealed class GoalService(HttpClient httpClient) : IGoalService
{
    private const string CreateGoalEndpoint = "/api/gateway/goals";

    /// <summary>
    /// Creates a goal by calling the Gateway BFF endpoint.
    /// </summary>
    /// <remarks>
    /// Sends multipart form data with <c>name</c> and an optional <c>image</c> file part.
    /// </remarks>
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

        using var response = await httpClient.PostAsync(CreateGoalEndpoint, content, cancellationToken);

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
}
