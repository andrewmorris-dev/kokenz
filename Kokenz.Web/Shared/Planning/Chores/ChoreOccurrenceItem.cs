namespace Kokenz.Web.Shared.Planning.Chores;

public sealed record ChoreOccurrenceItem(
    Guid Id,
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

