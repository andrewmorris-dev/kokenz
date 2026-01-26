using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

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
