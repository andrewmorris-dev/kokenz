using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

[OutboxEvent("auth.users.welcome-email-requested")]
public sealed record WelcomeEmailRequested(
    Guid UserId,
    string Email,
    string Milestone,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
