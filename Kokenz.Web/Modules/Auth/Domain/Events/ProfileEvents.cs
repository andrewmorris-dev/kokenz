using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Events;

public sealed record ChildProfileCreated(Guid ProfileId, Guid UserId, string DisplayName) : Event;

public sealed record ParentProfileCreated(Guid ProfileId, Guid UserId, string DisplayName) : Event;

public sealed record ChildProfileEnabled(Guid ProfileId, Guid UserId) : Event;

public sealed record ChildProfileDisabled(Guid ProfileId, Guid UserId) : Event;

public sealed record ParentPinSet(Guid ProfileId, Guid UserId) : Event;

public sealed record ParentPinChanged(Guid ProfileId, Guid UserId) : Event;

public sealed record ParentPinResetRequested(string Email, string ResetToken, Guid RequestId) : Event;

public sealed record ParentPinResetCompleted(Guid ProfileId, Guid UserId, string Email, Guid RequestId) : Event;
