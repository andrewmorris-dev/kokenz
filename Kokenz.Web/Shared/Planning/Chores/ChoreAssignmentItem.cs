namespace Kokenz.Web.Shared.Planning.Chores;

public sealed record ChoreAssignmentItem(
    Guid Id,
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

