using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

/// <summary>
/// Domain event raised when a billing plan is created.
/// </summary>
public sealed record PlanCreated(
    Guid PlanId,
    string Key,
    string DisplayName,
    PlanType Type,
    int TrialDays,
    bool IsDefault) : Event;

/// <summary>
/// Domain event raised when a plan display name is changed.
/// </summary>
public sealed record PlanRenamed(
    Guid PlanId,
    string DisplayName) : Event;

/// <summary>
/// Domain event raised when a plan's trial-day setting is changed.
/// </summary>
public sealed record PlanTrialDaysChanged(
    Guid PlanId,
    int TrialDays) : Event;

/// <summary>
/// Domain event raised when the default plan changes.
/// </summary>
/// <remarks>
/// The previous default id can be <c>null</c> when no default plan existed.
/// </remarks>
public sealed record DefaultPlanChanged(
    Guid? PreviousPlanId,
    Guid NewPlanId) : Event;

/// <summary>
/// Domain event raised when a plan is activated.
/// </summary>
public sealed record PlanActivated(Guid PlanId) : Event;

/// <summary>
/// Domain event raised when a plan is deactivated.
/// </summary>
public sealed record PlanDeactivated(Guid PlanId) : Event;
