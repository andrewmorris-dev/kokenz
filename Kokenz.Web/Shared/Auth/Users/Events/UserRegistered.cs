using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

/// <summary>
/// Outbox integration event published when a user registers.
/// </summary>
/// <param name="UserId">The registered user id.</param>
/// <param name="Email">The registered email address.</param>
/// <param name="Provider">The registration provider identifier.</param>
/// <param name="EmailConfirmed">Whether the user's email is confirmed at registration time.</param>
/// <param name="PlanKey">Optional selected plan key at registration.</param>
/// <param name="PlanInterval">Optional selected plan interval at registration.</param>
/// <param name="PlanPriceId">Optional selected plan price id at registration.</param>
/// <param name="OccurredOn">When the registration occurred (UTC).</param>
[OutboxEvent("auth.users.registered")]
public sealed record UserRegistered(
    Guid UserId,
    string Email,
    string Provider,
    bool EmailConfirmed,
    string? PlanKey,
    string? PlanInterval,
    Guid? PlanPriceId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
