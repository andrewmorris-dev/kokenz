using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for locking profile selection (idle lock).
/// </summary>
public class LockProfileSelection
{
    /// <summary>
    /// Request to lock the current device session's profile selection.
    /// </summary>
    public sealed record Request : IAuthorizeRequest
    {
        IReadOnlyCollection<string> IAuthorizeRequest.Policies => Array.Empty<string>();
    }

    /// <summary>
    /// Indicates the lock operation completed.
    /// </summary>
    public sealed record Response
    {
        public static readonly Response Instance = new();
    }
}
