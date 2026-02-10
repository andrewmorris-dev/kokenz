using Kokenz.Shared.Results;

namespace Kokenz.Shared.App.Chores;

/// <summary>
/// UI-facing service for interacting with chore scheduling and completion.
/// </summary>
/// <remarks>
/// The interface is shared so UI code can remain stable across execution modes (server vs WebAssembly).
/// Implementations may execute in-process on the server or use HTTP to call the Gateway BFF (<c>/api/gateway/*</c>).
/// </remarks>
public interface IChoreService
{
    Task<Result<Guid>> CreateAssignment(ChoreAssignmentCreateRequest request, CancellationToken cancellationToken = default);

    Task<Result<ChoreAssignmentsListModel>> GetAssignments(
        Guid? childProfileId = null,
        CancellationToken cancellationToken = default);

    Task<Result<ChoreOccurrencesListModel>> GetMyOccurrences(
        int take = 50,
        CancellationToken cancellationToken = default);

    Task<Result<ChoreOccurrencesListModel>> GetPendingOccurrences(
        int take = 50,
        CancellationToken cancellationToken = default);

    Task<Result<ChoreOccurrenceModel>> CompleteOccurrence(
        Guid occurrenceId,
        CancellationToken cancellationToken = default);

    Task<Result<ChoreOccurrenceModel>> ApproveOccurrence(
        Guid occurrenceId,
        string? reason = null,
        CancellationToken cancellationToken = default);

    Task<Result<ChoreOccurrenceModel>> RejectOccurrence(
        Guid occurrenceId,
        string? reason = null,
        CancellationToken cancellationToken = default);
}

