using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for disabling a child profile.
/// </summary>
public class DisableChildProfile
{
    /// <summary>
    /// Request to disable a child profile.
    /// </summary>
    /// <param name="ProfileId">The id of the child profile to disable.</param>
    /// <remarks>
    /// When executed in-process via <c>HandlerInvoker</c>, this request requires the parent profile policy.
    /// </remarks>
    public record Request(Guid ProfileId) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    /// <summary>
    /// Result of a successful disable operation.
    /// </summary>
    /// <param name="ProfileId">The id of the profile that was updated.</param>
    /// <param name="IsActive"><c>false</c> when the profile is disabled.</param>
    public record Response(Guid ProfileId, bool IsActive);
}
