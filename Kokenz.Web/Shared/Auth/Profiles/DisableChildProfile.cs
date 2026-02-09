using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

public class DisableChildProfile
{
    public record Request(Guid ProfileId) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public record Response(Guid ProfileId, bool IsActive);
}
