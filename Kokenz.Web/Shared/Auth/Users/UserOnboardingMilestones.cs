namespace Kokenz.Web.Shared.Auth.Users;

/// <summary>
/// Defines onboarding milestone identifiers and storage conventions.
/// </summary>
public static class UserOnboardingMilestones
{
    /// <summary>
    /// Milestone indicating the user is eligible for a welcome email.
    /// </summary>
    public const string WelcomeEligible = "welcome";
    /// <summary>
    /// Attribute group used when storing onboarding milestones as generic attributes.
    /// </summary>
    public const string AttributeGroup = "auth.users.onboarding";

    /// <summary>
    /// Builds the attribute key for a given milestone.
    /// </summary>
    /// <param name="milestone">The milestone identifier.</param>
    /// <returns>The attribute key used for storage.</returns>
    public static string AttributeKey(string milestone)
        => $"onboarding.{milestone}";
}
