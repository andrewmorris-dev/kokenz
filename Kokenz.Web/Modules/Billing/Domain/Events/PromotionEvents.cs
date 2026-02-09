using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

/// <summary>
/// Domain event raised when a promotion is created.
/// </summary>
public sealed record PromotionCreated(
    Guid PromotionId,
    Guid PlanId,
    PlanChannel Channel,
    string Label,
    string Note,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn) : Event;

/// <summary>
/// Domain event raised when promotion copy (label/note) is updated.
/// </summary>
public sealed record PromotionCopyUpdated(
    Guid PromotionId,
    Guid PlanId,
    string Label,
    string Note) : Event;

/// <summary>
/// Domain event raised when a promotion start/end window changes.
/// </summary>
public sealed record PromotionWindowChanged(
    Guid PromotionId,
    Guid PlanId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn) : Event;

/// <summary>
/// Domain event raised when a promotion is activated.
/// </summary>
public sealed record PromotionActivated(Guid PromotionId, Guid PlanId) : Event;

/// <summary>
/// Domain event raised when a promotion is deactivated.
/// </summary>
public sealed record PromotionDeactivated(Guid PromotionId, Guid PlanId) : Event;
