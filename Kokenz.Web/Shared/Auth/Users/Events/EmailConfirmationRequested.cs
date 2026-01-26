using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

[OutboxEvent("auth.users.email-confirmation-requested")]
public sealed record EmailConfirmationRequested(
    Guid UserId,
    string Email,
    string ConfirmationUrl,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
