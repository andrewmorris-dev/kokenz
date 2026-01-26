using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

public sealed record PromotionCreated(
    Guid PromotionId,
    Guid PlanId,
    PlanChannel Channel,
    string Label,
    string Note,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn) : Event;

public sealed record PromotionCopyUpdated(
    Guid PromotionId,
    Guid PlanId,
    string Label,
    string Note) : Event;

public sealed record PromotionWindowChanged(
    Guid PromotionId,
    Guid PlanId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn) : Event;

public sealed record PromotionActivated(Guid PromotionId, Guid PlanId) : Event;

public sealed record PromotionDeactivated(Guid PromotionId, Guid PlanId) : Event;
