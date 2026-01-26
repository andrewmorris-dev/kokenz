namespace Kokenz.Web.Shared.Auth.Users;

public static class UserOnboardingMilestones
{
    public const string WelcomeEligible = "welcome";
    public const string AttributeGroup = "auth.users.onboarding";

    public static string AttributeKey(string milestone)
        => $"onboarding.{milestone}";
}
