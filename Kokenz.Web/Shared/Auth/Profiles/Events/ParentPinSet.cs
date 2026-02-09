using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

/// <summary>
/// Outbox integration event published when a parent PIN is set for the first time.
/// </summary>
/// <param name="ProfileId">The parent profile id.</param>
/// <param name="HouseholdId">The household that owns the profile.</param>
/// <param name="OccurredOn">When the PIN was set (UTC).</param>
[OutboxEvent("auth.profiles.parent-pin-set")]
public sealed record ParentPinSet(
    Guid ProfileId,
    Guid HouseholdId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
