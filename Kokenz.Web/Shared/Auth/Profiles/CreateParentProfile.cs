using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

public class CreateParentProfile
{
    public record Request(string Name) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue = [];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    public record Response(Guid ProfileId, bool Created);
}
