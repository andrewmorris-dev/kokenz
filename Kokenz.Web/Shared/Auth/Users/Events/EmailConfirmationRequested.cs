using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

/// <summary>
/// Outbox integration event published when an email confirmation link is requested.
/// </summary>
/// <param name="UserId">The user id the confirmation applies to.</param>
/// <param name="Email">The email address to confirm.</param>
/// <param name="ConfirmationUrl">The confirmation callback URL.</param>
/// <param name="OccurredOn">When the request was made (UTC).</param>
/// <param name="RequestId">A request correlation id used for deduplication and tracing.</param>
[OutboxEvent("auth.users.email-confirmation-requested")]
public sealed record EmailConfirmationRequested(
    Guid UserId,
    string Email,
    string ConfirmationUrl,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
