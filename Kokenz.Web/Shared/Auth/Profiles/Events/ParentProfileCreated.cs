using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

[OutboxEvent("auth.profiles.parent-created")]
public sealed record ParentProfileCreated(
    Guid ProfileId,
    Guid HouseholdId,
    string DisplayName,
    string ProfileType,
    DateTimeOffset OccurredOn) : IOutboxEvent;
