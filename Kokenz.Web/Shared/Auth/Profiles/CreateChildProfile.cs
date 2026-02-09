using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for creating a child profile.
/// </summary>
public class CreateChildProfile
{
    /// <summary>
    /// Request to create a new child profile in the active household.
    /// </summary>
    /// <param name="Name">The display name for the child profile.</param>
    /// <remarks>
    /// When executed in-process via <c>HandlerInvoker</c>, this request requires the parent profile policy.
    /// </remarks>
    public record Request(string Name) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    /// <summary>
    /// Result of a successful create operation.
    /// </summary>
    /// <param name="ProfileId">The id of the newly created child profile.</param>
    public record Response(Guid ProfileId);
}
