using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

/// <summary>
/// Outbox integration event published when a parent PIN reset is requested.
/// </summary>
/// <param name="Email">The account email address for the reset flow.</param>
/// <param name="ResetToken">The issued reset token.</param>
/// <param name="OccurredOn">When the reset was requested (UTC).</param>
/// <param name="RequestId">A request correlation id used for deduplication and tracing.</param>
[OutboxEvent("auth.profiles.parent-pin-reset-requested")]
public sealed record ParentPinResetRequested(
    string Email,
    string ResetToken,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
