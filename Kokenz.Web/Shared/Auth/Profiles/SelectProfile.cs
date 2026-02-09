namespace Kokenz.Web.Shared.Auth.Profiles;

/// <summary>
/// Defines the shared request/response contract for selecting an active profile for the current device session.
/// </summary>
public class SelectProfile
{
    /// <summary>
    /// Request to select a profile.
    /// </summary>
    /// <param name="ProfileId">The id of the profile to select.</param>
    /// <param name="Pin">Optional parent PIN. Required when selecting a parent profile.</param>
    public record Request(Guid ProfileId, string? Pin);

    /// <summary>
    /// Result of a successful profile selection.
    /// </summary>
    /// <param name="ProfileId">The selected profile id.</param>
    /// <param name="ProfileType">The profile type (for example <c>parent</c> or <c>child</c>).</param>
    /// <param name="DeviceSessionToken">A device session token to persist profile selection across requests.</param>
    /// <param name="ParentVerifiedUntilUtc">
    /// When selecting a parent profile, the UTC time until which the parent PIN is considered verified for idle lock purposes.
    /// </param>
    public record Response(
        Guid ProfileId,
        string ProfileType,
        string DeviceSessionToken,
        DateTimeOffset? ParentVerifiedUntilUtc);
}
