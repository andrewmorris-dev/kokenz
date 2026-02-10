using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Planning.Chores;

public class CreateChoreAssignment
{
    public sealed record Request(
        Guid ChildProfileId,
        string Name,
        int TokenAmount,
        bool RequiresApproval,
        string RecurrenceUnit,
        int RecurrenceInterval,
        IReadOnlyList<string>? Weekdays,
        DateTimeOffset FirstDueAtUtc,
        int OpensBeforeDueMinutes,
        int ClosesAfterDueMinutes,
        DateTimeOffset? EndsOnUtc = null) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(Guid AssignmentId);
}

