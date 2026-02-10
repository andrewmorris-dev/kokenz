namespace Kokenz.Web.Platform.Core.Identity;

/// <summary>
/// Shared authorization policy names used across modules.
/// </summary>
public static class IdentityPolicyNames
{
    public const string ParentProfile = "RequireParentProfile";
    public const string ChildProfile = "RequireChildProfile";
    public const string Admin = "RequireAdmin";
    public const string ActiveAccount = "RequireActiveAccount";
}
