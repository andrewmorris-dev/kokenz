namespace Kokenz.Web.Shared.Auth.Users;

public class RecordOnboardingMilestone
{
    public sealed record Request(string Milestone);

    public sealed record Response(string Milestone, bool Recorded);
}
