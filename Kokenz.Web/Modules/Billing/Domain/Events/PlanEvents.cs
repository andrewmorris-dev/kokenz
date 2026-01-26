using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

public sealed record PlanCreated(
    Guid PlanId,
    string Key,
    string DisplayName,
    PlanType Type,
    int TrialDays,
    bool IsDefault) : Event;

public sealed record PlanRenamed(
    Guid PlanId,
    string DisplayName) : Event;

public sealed record PlanTrialDaysChanged(
    Guid PlanId,
    int TrialDays) : Event;

public sealed record DefaultPlanChanged(
    Guid? PreviousPlanId,
    Guid NewPlanId) : Event;

public sealed record PlanActivated(Guid PlanId) : Event;

public sealed record PlanDeactivated(Guid PlanId) : Event;
