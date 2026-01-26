using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

[OutboxEvent("auth.profiles.parent-pin-changed")]
public sealed record ParentPinChanged(
    Guid ProfileId,
    Guid UserId,
    DateTimeOffset OccurredOn) : IOutboxEvent;
