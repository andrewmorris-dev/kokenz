using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

/// <summary>
/// Outbox integration event published when a parent PIN reset is completed.
/// </summary>
/// <param name="ProfileId">The parent profile id.</param>
/// <param name="HouseholdId">The household that owns the profile.</param>
/// <param name="Email">The account email address used for the reset flow.</param>
/// <param name="OccurredOn">When the reset was completed (UTC).</param>
/// <param name="RequestId">A request correlation id used for deduplication and tracing.</param>
[OutboxEvent("auth.profiles.parent-pin-reset-completed")]
public sealed record ParentPinResetCompleted(
    Guid ProfileId,
    Guid HouseholdId,
    string Email,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
