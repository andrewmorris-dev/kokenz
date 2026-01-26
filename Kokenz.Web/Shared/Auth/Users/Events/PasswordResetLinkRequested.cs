using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

[OutboxEvent("auth.users.password-reset-link-requested")]
public sealed record PasswordResetLinkRequested(
    Guid UserId,
    string Email,
    string ResetUrl,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
