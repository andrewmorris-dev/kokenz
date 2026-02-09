using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

[OutboxEvent("auth.profiles.child-disabled")]
public sealed record ChildProfileDisabled(
    Guid ProfileId,
    Guid HouseholdId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
