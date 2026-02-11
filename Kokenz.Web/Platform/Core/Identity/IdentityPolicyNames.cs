namespace Kokenz.Web.Platform.Core.Identity;

/// <summary>
/// Shared authorization policy names used across modules.
/// </summary>
public static class IdentityPolicyNames
{
    /// <summary>
    /// Requires an active profile selection (parent or child) for the current device session.
    /// </summary>
    public const string Profile = "RequireProfile";

    public const string ParentProfile = "RequireParentProfile";
    public const string ChildProfile = "RequireChildProfile";
    public const string Admin = "RequireAdmin";
    public const string ActiveAccount = "RequireActiveAccount";
}
