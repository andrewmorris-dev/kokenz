using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Planning.Chores;

public class CompleteChoreOccurrence
{
    public sealed record Request(Guid OccurrenceId) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ChildProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(ChoreOccurrenceItem Occurrence);
}

