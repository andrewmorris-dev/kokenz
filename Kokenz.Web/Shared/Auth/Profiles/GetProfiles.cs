using Kokenz.Web.Platform.Core.Identity;

namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for listing profiles visible to the current user.
/// </summary>
public class GetProfiles
{
    /// <summary>
    /// Request to list profiles for the current user.
    /// </summary>
    public sealed record Request : IAuthorizeRequest
    {
        private static readonly string[] PoliciesValue = [];

        IReadOnlyCollection<string> IAuthorizeRequest.Policies => PoliciesValue;
    }

    /// <summary>
    /// Response containing the available profiles and the currently active selection (if any).
    /// </summary>
    /// <param name="Profiles">Profiles the current user can access.</param>
    /// <param name="ActiveProfileId">The currently active profile id for this device session, when available.</param>
    public record Response(IReadOnlyCollection<ProfileSummary> Profiles, Guid? ActiveProfileId);

    /// <summary>
    /// Lightweight summary of a profile used for profile selection and listing.
    /// </summary>
    /// <param name="Id">The profile identifier.</param>
    /// <param name="Name">The display name.</param>
    /// <param name="Type">The profile type (for example <c>parent</c> or <c>child</c>).</param>
    /// <param name="IsActive">Whether the profile is currently active (not deleted and not inactivated).</param>
    /// <param name="RequiresPin">Whether selecting this profile requires a parent PIN.</param>
    /// <param name="IsPinLocked">Whether PIN verification is currently locked out for this profile.</param>
    public record ProfileSummary(
        Guid Id,
        string Name,
        string Type,
        bool IsActive,
        bool RequiresPin,
        bool IsPinLocked);
}
