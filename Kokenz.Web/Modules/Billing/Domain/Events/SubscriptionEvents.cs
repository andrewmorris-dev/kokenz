using Kokenz.Web.Platform.Core.Domain.Common;
using Kokenz.Web.Modules.Billing.Domain.Model;

namespace Kokenz.Web.Modules.Billing.Domain.Events;

public sealed record SubscriptionTrialStarted(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

public sealed record SubscriptionActivated(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

public sealed record SubscriptionPastDue(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

public sealed record SubscriptionCanceled(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn,
    DateTimeOffset? CanceledOn) : Event;

public sealed record SubscriptionExpired(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

public sealed record SubscriptionRenewed(
    Guid SubscriptionId,
    Guid UserId,
    Guid PlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId,
    DateTimeOffset CurrentPeriodStartsOn,
    DateTimeOffset CurrentPeriodEndsOn) : Event;

public sealed record SubscriptionPlanChanged(
    Guid SubscriptionId,
    Guid UserId,
    Guid PreviousPlanId,
    Guid NewPlanId,
    PaymentProvider Provider,
    string ProviderSubscriptionId) : Event;
