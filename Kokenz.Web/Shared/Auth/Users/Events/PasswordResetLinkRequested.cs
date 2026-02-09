using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

/// <summary>
/// Outbox integration event published when a password reset link is requested.
/// </summary>
/// <param name="UserId">The user id associated with the account.</param>
/// <param name="Email">The recipient email address.</param>
/// <param name="ResetUrl">The reset callback URL.</param>
/// <param name="OccurredOn">When the request was made (UTC).</param>
/// <param name="RequestId">A request correlation id used for deduplication and tracing.</param>
[OutboxEvent("auth.users.password-reset-link-requested")]
public sealed record PasswordResetLinkRequested(
    Guid UserId,
    string Email,
    string ResetUrl,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
