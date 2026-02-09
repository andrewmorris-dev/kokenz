using Kokenz.Web.Platform.Core.Domain.Common;

namespace Kokenz.Web.Modules.Auth.Domain.Events;

/// <summary>
/// Domain event raised when a child profile is created.
/// </summary>
public sealed record ChildProfileCreated(Guid ProfileId, Guid HouseholdId, string DisplayName) : Event;

/// <summary>
/// Domain event raised when a parent profile is created.
/// </summary>
public sealed record ParentProfileCreated(Guid ProfileId, Guid HouseholdId, string DisplayName) : Event;

/// <summary>
/// Domain event raised when a child profile is enabled (activated).
/// </summary>
public sealed record ChildProfileEnabled(Guid ProfileId, Guid HouseholdId) : Event;

/// <summary>
/// Domain event raised when a child profile is disabled (deactivated).
/// </summary>
public sealed record ChildProfileDisabled(Guid ProfileId, Guid HouseholdId) : Event;

/// <summary>
/// Domain event raised when a parent PIN is set for the first time.
/// </summary>
public sealed record ParentPinSet(Guid ProfileId, Guid HouseholdId) : Event;

/// <summary>
/// Domain event raised when an existing parent PIN is changed.
/// </summary>
public sealed record ParentPinChanged(Guid ProfileId, Guid HouseholdId) : Event;

/// <summary>
/// Domain event raised when a parent PIN reset is requested.
/// </summary>
public sealed record ParentPinResetRequested(string Email, string ResetToken, Guid RequestId) : Event;

/// <summary>
/// Domain event raised when a parent PIN reset is completed.
/// </summary>
public sealed record ParentPinResetCompleted(Guid ProfileId, Guid HouseholdId, string Email, Guid RequestId) : Event;
