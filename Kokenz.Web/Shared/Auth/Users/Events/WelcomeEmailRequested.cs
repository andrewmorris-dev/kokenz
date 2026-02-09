using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Users.Events;

/// <summary>
/// Outbox integration event published when a welcome email is requested for a user.
/// </summary>
/// <param name="UserId">The user id the welcome email applies to.</param>
/// <param name="Email">The recipient email address.</param>
/// <param name="Milestone">The milestone that triggered the welcome email.</param>
/// <param name="OccurredOn">When the request was made (UTC).</param>
/// <param name="RequestId">A request correlation id used for deduplication and tracing.</param>
[OutboxEvent("auth.users.welcome-email-requested")]
public sealed record WelcomeEmailRequested(
    Guid UserId,
    string Email,
    string Milestone,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
