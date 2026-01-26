using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

public sealed record PlanPriceCreated(
    Guid PlanPriceId,
    Guid PlanId,
    PlanInterval Interval,
    PlanChannel Channel,
    string Currency,
    int AmountCents,
    PaymentProvider Provider,
    string? ProviderProductId,
    string? ProviderPriceId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn) : Event;

public sealed record PlanPriceProviderLinked(
    Guid PlanPriceId,
    Guid PlanId,
    PaymentProvider Provider,
    string? ProviderProductId,
    string? ProviderPriceId) : Event;

public sealed record PlanPriceWindowChanged(
    Guid PlanPriceId,
    Guid PlanId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn) : Event;

public sealed record PlanPriceActivated(Guid PlanPriceId, Guid PlanId) : Event;

public sealed record PlanPriceDeactivated(Guid PlanPriceId, Guid PlanId) : Event;
