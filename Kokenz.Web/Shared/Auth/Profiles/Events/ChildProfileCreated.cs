using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

[OutboxEvent("auth.profiles.child-created")]
public sealed record ChildProfileCreated(
    Guid ProfileId,
    Guid HouseholdId,
    string DisplayName,
    string ProfileType,
    DateTimeOffset OccurredOn) : IOutboxEvent;
