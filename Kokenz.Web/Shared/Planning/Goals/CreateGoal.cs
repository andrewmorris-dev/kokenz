using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Planning.Goals;

public class CreateGoal
{
    public record Request(string Name) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile,
            IdentityPolicyNames.ActiveAccount
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public record Response(Guid Id);
}
