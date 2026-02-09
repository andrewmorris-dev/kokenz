using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for creating a parent profile.
/// </summary>
public class CreateParentProfile
{
    /// <summary>
    /// Request to create a new parent profile.
    /// </summary>
    /// <param name="Name">The display name for the parent profile.</param>
    public record Request(string Name) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue = [];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    /// <summary>
    /// Result of a create operation.
    /// </summary>
    /// <param name="ProfileId">The id of the parent profile.</param>
    /// <param name="Created">Whether a new profile was created (<c>true</c>) or an existing profile was returned (<c>false</c>).</param>
    public record Response(Guid ProfileId, bool Created);
}
