using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

/// <summary>
/// Outbox integration event published when a child profile is disabled.
/// </summary>
/// <param name="ProfileId">The id of the profile that was disabled.</param>
/// <param name="HouseholdId">The household that owns the profile.</param>
/// <param name="OccurredOn">When the profile was disabled (UTC).</param>
[OutboxEvent("auth.profiles.child-disabled")]
public sealed record ChildProfileDisabled(
    Guid ProfileId,
    Guid HouseholdId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
