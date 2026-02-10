using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Planning.Chores;

public class GetChoreAssignments
{
    public sealed record Request(Guid? ChildProfileId = null) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(IReadOnlyList<ChoreAssignmentItem> Assignments);
}

