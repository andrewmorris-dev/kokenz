using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Planning.Chores;

public class GetMyChoreOccurrences
{
    public sealed record Request(int Take = 50) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ChildProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public sealed record Response(IReadOnlyList<ChoreOccurrenceItem> Occurrences);
}

