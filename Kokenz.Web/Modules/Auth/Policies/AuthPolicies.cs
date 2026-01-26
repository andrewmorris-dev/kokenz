namespace Kokenz.Web.Modules.Auth.Policies;

public static class AuthPolicies
{
    public const string RequireProfile = "RequireProfile";
    public const string ParentProfile = "RequireParentProfile";
    public const string ProfileTokenExchange = "ProfileTokenExchange";
    public const string Admin = "RequireAdmin";
    public const string ActiveAccount = "RequireActiveAccount";
}
