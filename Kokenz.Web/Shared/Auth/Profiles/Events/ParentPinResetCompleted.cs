using Kokenz.Web.Platform.Base;

namespace Kokenz.Web.Shared.Auth.Profiles.Events;

[OutboxEvent("auth.profiles.parent-pin-reset-completed")]
public sealed record ParentPinResetCompleted(
    Guid ProfileId,
    Guid HouseholdId,
    string Email,
    DateTimeOffset OccurredOn,
    Guid RequestId) : IOutboxEvent, IEventWithRequestId;
