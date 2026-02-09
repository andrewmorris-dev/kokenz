using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

/// <summary>
/// Outbox integration event published when a parent PIN is changed.
/// </summary>
/// <param name="ProfileId">The parent profile id.</param>
/// <param name="HouseholdId">The household that owns the profile.</param>
/// <param name="OccurredOn">When the PIN was changed (UTC).</param>
[OutboxEvent("auth.profiles.parent-pin-changed")]
public sealed record ParentPinChanged(
    Guid ProfileId,
    Guid HouseholdId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
