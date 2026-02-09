using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for setting or changing the parent profile PIN.
/// </summary>
public class SetParentPin
{
    /// <summary>
    /// Request to set or update the parent PIN.
    /// </summary>
    /// <param name="NewPin">The new PIN to set.</param>
    /// <param name="CurrentPin">The current PIN, required when a PIN is already set.</param>
    /// <remarks>
    /// When executed in-process via <c>HandlerInvoker</c>, this request requires the parent profile policy.
    /// </remarks>
    public record Request(string NewPin, string? CurrentPin) : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue =
        [
            IdentityPolicyNames.ParentProfile
        ];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    /// <summary>
    /// Result of a successful update.
    /// </summary>
    /// <param name="ProfileId">The parent profile id whose PIN was updated.</param>
    public record Response(Guid ProfileId);
}
