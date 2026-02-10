namespace Kokenz.Shared.App.Chores;

public sealed record ChoreAssignmentModel(
    Guid AssignmentId,
    Guid ChildProfileId,
    string Name,
    int TokenAmount,
    bool RequiresApproval,
    string RecurrenceUnit,
    int RecurrenceInterval,
    IReadOnlyList<string> Weekdays,
    DateTimeOffset FirstDueAtUtc,
    int OpensBeforeDueMinutes,
    int ClosesAfterDueMinutes,
    DateTimeOffset? EndsOnUtc);

