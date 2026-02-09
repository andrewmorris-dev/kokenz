using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

/// <summary>
/// Domain event raised when a plan price (offer) is created.
/// </summary>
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

/// <summary>
/// Domain event raised when provider identifiers are linked to a plan price.
/// </summary>
public sealed record PlanPriceProviderLinked(
    Guid PlanPriceId,
    Guid PlanId,
    PaymentProvider Provider,
    string? ProviderProductId,
    string? ProviderPriceId) : Event;

/// <summary>
/// Domain event raised when a plan price availability window changes.
/// </summary>
public sealed record PlanPriceWindowChanged(
    Guid PlanPriceId,
    Guid PlanId,
    DateTimeOffset? StartsOn,
    DateTimeOffset? EndsOn) : Event;

/// <summary>
/// Domain event raised when a plan price is activated.
/// </summary>
public sealed record PlanPriceActivated(Guid PlanPriceId, Guid PlanId) : Event;

/// <summary>
/// Domain event raised when a plan price is deactivated.
/// </summary>
public sealed record PlanPriceDeactivated(Guid PlanPriceId, Guid PlanId) : Event;
