using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Kokenz.Web.Client.Services;

internal sealed class GoalService(HttpClient httpClient) : IGoalService
{
    private const string CreateGoalEndpoint = "/api/gateway/goals";

    public async Task<GoalCreateResult> Create(string name, GoalImageUpload? image, CancellationToken cancellationToken = default)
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
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GoalCreateResult>(cancellationToken: cancellationToken);
        return result ?? throw new InvalidOperationException("Goal creation did not return a result.");
    }
}
