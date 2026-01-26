using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

[OutboxEvent("auth.profiles.child-enabled")]
public sealed record ChildProfileEnabled(
    Guid ProfileId,
    Guid UserId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
