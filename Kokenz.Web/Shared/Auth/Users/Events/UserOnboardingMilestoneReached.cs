using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

/// <summary>
/// Outbox integration event published when an onboarding milestone is reached.
/// </summary>
/// <param name="UserId">The user id that reached the milestone.</param>
/// <param name="Email">The user's email address.</param>
/// <param name="Milestone">The milestone identifier.</param>
/// <param name="OccurredOn">When the milestone was recorded (UTC).</param>
[OutboxEvent("auth.users.onboarding-milestone-reached")]
public sealed record UserOnboardingMilestoneReached(
    Guid UserId,
    string Email,
    string Milestone,
    DateTimeOffset OccurredOn) : IOutboxEvent;
