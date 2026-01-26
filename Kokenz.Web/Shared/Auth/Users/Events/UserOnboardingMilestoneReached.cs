using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

[OutboxEvent("auth.users.onboarding-milestone-reached")]
public sealed record UserOnboardingMilestoneReached(
    Guid UserId,
    string Email,
    string Milestone,
    DateTimeOffset OccurredOn) : IOutboxEvent;
