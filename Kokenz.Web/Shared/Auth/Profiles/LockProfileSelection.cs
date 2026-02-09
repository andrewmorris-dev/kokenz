using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

public class LockProfileSelection
{
    public sealed record Request : IAuthorizeRequest
    {
        IReadOnlyCollection<string> IAuthorizeRequest.Policies => Array.Empty<string>();
    }

    public sealed record Response;
}

