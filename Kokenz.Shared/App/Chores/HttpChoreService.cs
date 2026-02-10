using System.Net;
using System.Net.Http.Json;
using Kokenz.Shared.Results;

namespace Kokenz.Shared.App.Chores;

/// <summary>
/// HTTP transport implementation of <see cref="IChoreService"/>.
/// </summary>
/// <remarks>
/// This implementation calls the Gateway BFF endpoints and expects <see cref="Result{T}"/> envelope responses.
/// </remarks>
internal sealed class HttpChoreService(HttpClient httpClient) : IChoreService
{
    private const string AssignmentsEndpoint = "/api/gateway/chores/assignments";
    private const string OccurrencesEndpoint = "/api/gateway/chores/occurrences";

    public async Task<Result<Guid>> CreateAssignment(ChoreAssignmentCreateRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync(AssignmentsEndpoint, request, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<Guid>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to create chore assignment.",
            "Create chore assignment response was empty.",
            (int)statusCode);

        return Result<Guid>.Failure(problem);
    }

    public async Task<Result<ChoreAssignmentsListModel>> GetAssignments(
        Guid? childProfileId = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = childProfileId is { } id && id != Guid.Empty
            ? $"{AssignmentsEndpoint}?childProfileId={id:D}"
            : AssignmentsEndpoint;

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<ChoreAssignmentsListModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load chore assignments.",
            "Chore assignments response was empty.",
            (int)statusCode);

        return Result<ChoreAssignmentsListModel>.Failure(problem);
    }

    public async Task<Result<ChoreOccurrencesListModel>> GetMyOccurrences(int take = 50, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{OccurrencesEndpoint}/me?take={take}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<ChoreOccurrencesListModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load chore occurrences.",
            "Chore occurrences response was empty.",
            (int)statusCode);

        return Result<ChoreOccurrencesListModel>.Failure(problem);
    }

    public async Task<Result<ChoreOccurrencesListModel>> GetPendingOccurrences(int take = 50, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{OccurrencesEndpoint}/pending?take={take}";

        using var response = await httpClient.GetAsync(endpoint, cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<ChoreOccurrencesListModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to load pending chore occurrences.",
            "Pending chore occurrences response was empty.",
            (int)statusCode);

        return Result<ChoreOccurrencesListModel>.Failure(problem);
    }

    public async Task<Result<ChoreOccurrenceModel>> CompleteOccurrence(Guid occurrenceId, CancellationToken cancellationToken = default)
    {
        var endpoint = $"{OccurrencesEndpoint}/{occurrenceId:D}/complete";

        using var response = await httpClient.PostAsJsonAsync(endpoint, new EmptyBody(), cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<ChoreOccurrenceModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to complete chore occurrence.",
            "Complete chore occurrence response was empty.",
            (int)statusCode);

        return Result<ChoreOccurrenceModel>.Failure(problem);
    }

    public async Task<Result<ChoreOccurrenceModel>> ApproveOccurrence(
        Guid occurrenceId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{OccurrencesEndpoint}/{occurrenceId:D}/approve";

        using var response = await httpClient.PostAsJsonAsync(endpoint, new ReasonBody(reason), cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<ChoreOccurrenceModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to approve chore occurrence.",
            "Approve chore occurrence response was empty.",
            (int)statusCode);

        return Result<ChoreOccurrenceModel>.Failure(problem);
    }

    public async Task<Result<ChoreOccurrenceModel>> RejectOccurrence(
        Guid occurrenceId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var endpoint = $"{OccurrencesEndpoint}/{occurrenceId:D}/reject";

        using var response = await httpClient.PostAsJsonAsync(endpoint, new ReasonBody(reason), cancellationToken);

        var payload = await response.Content.ReadFromJsonAsync<Result<ChoreOccurrenceModel>>(cancellationToken: cancellationToken);
        if (payload is not null)
        {
            return payload;
        }

        var statusCode = response.IsSuccessStatusCode
            ? HttpStatusCode.InternalServerError
            : response.StatusCode;

        var problem = new ResultProblem(
            "Failed to reject chore occurrence.",
            "Reject chore occurrence response was empty.",
            (int)statusCode);

        return Result<ChoreOccurrenceModel>.Failure(problem);
    }

    private sealed record EmptyBody;
    private sealed record ReasonBody(string? Reason);
}

