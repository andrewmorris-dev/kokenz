namespace Kokenz.Shared.App.Chores;

public sealed record ChoreOccurrenceModel(
    Guid OccurrenceId,
    Guid AssignmentId,
    Guid ChildProfileId,
    string ChoreName,
    int TokenAmount,
    bool RequiresApproval,
    DateTimeOffset DueAtUtc,
    DateTimeOffset OpensAtUtc,
    DateTimeOffset ClosesAtUtc,
    string Status,
    Guid? CompletedByProfileId,
    DateTimeOffset? CompletedOnUtc,
    Guid? DecidedByProfileId,
    DateTimeOffset? DecidedOnUtc,
    string? DecisionReason);

