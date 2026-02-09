using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

public class SetParentPin
{
    public record Request(string NewPin, string? CurrentPin) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public record Response(Guid ProfileId);
}
