using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

/// <summary>
/// Outbox integration event published when a parent profile is created.
/// </summary>
/// <param name="ProfileId">The id of the created profile.</param>
/// <param name="HouseholdId">The household that owns the profile.</param>
/// <param name="DisplayName">The profile display name.</param>
/// <param name="ProfileType">The profile type (for example <c>parent</c>).</param>
/// <param name="OccurredOn">When the profile was created (UTC).</param>
[OutboxEvent("auth.profiles.parent-created")]
public sealed record ParentProfileCreated(
    Guid ProfileId,
    Guid HouseholdId,
    string DisplayName,
    string ProfileType,
    DateTimeOffset OccurredOn) : IOutboxEvent;
