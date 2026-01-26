using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

[OutboxEvent("auth.profiles.parent-pin-reset-requested")]
public sealed record ParentPinResetRequested(
    string Email,
    string ResetToken,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
