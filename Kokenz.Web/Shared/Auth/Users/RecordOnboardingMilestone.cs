namespace Kokenz.Web.Shared.Auth.Users;

/// <summary>
/// Defines the shared request/response contract for recording a user onboarding milestone.
/// </summary>
public class RecordOnboardingMilestone
{
    /// <summary>
    /// Request to record an onboarding milestone for the authenticated user.
    /// </summary>
    /// <param name="Milestone">The milestone identifier (for example <c>welcome</c>).</param>
    public sealed record Request(string Milestone);

    /// <summary>
    /// Result of a record attempt.
    /// </summary>
    /// <param name="Milestone">The normalized milestone identifier.</param>
    /// <param name="Recorded"><c>true</c> when the milestone was newly recorded; otherwise <c>false</c> if it already existed.</param>
    public sealed record Response(string Milestone, bool Recorded);
}
