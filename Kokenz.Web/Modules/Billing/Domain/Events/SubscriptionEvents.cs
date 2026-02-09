using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

/// <summary>
/// Domain event raised when a subscription enters a trialing state.
/// </summary>
public sealed record SubscriptionTrialStarted(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

/// <summary>
/// Domain event raised when a subscription becomes active.
/// </summary>
public sealed record SubscriptionActivated(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

/// <summary>
/// Domain event raised when a subscription enters a past-due state.
/// </summary>
public sealed record SubscriptionPastDue(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

/// <summary>
/// Domain event raised when a subscription is canceled.
/// </summary>
public sealed record SubscriptionCanceled(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn,
    DateTimeOffset? CanceledOn) : Event;

/// <summary>
/// Domain event raised when a subscription expires.
/// </summary>
public sealed record SubscriptionExpired(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

/// <summary>
/// Domain event raised when a subscription renews into a new billing period.
/// </summary>
public sealed record SubscriptionRenewed(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

/// <summary>
/// Domain event raised when a subscription changes from one plan to another.
/// </summary>
public sealed record SubscriptionPlanChanged(
    Guid SubscriptionId,
    Guid UserId,
    Guid PreviousPlanId,
    Guid NewPlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId) : Event;
