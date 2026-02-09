namespace Kokenz.Web.Modules.Billing.App.Problems;

internal sealed class PlanNotFoundException(Guid planId) : Exception
{
    public Guid PlanId { get; } = planId;
}

internal sealed class PlanKeyAlreadyExistsException(string key) : Exception
{
    public string Key { get; } = key;
}

internal sealed class DefaultPlanCannotBeDeactivatedException(Guid planId) : Exception
{
    public Guid PlanId { get; } = planId;
}

internal sealed class PlanMustBeActiveToSetDefaultException(Guid planId) : Exception
{
    public Guid PlanId { get; } = planId;
}

internal sealed class InvalidTrialDaysException(Guid planId, int trialDays) : Exception
{
    public Guid PlanId { get; } = planId;

    public int TrialDays { get; } = trialDays;
}

internal sealed class PlanPriceNotFoundException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

internal sealed class PlanPriceUnavailableException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

internal sealed class CheckoutNotRequiredException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

internal sealed class InvalidPlanChannelException(Guid planPriceId, string channel) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;

    public string Channel { get; } = channel;
}

internal sealed class StripePriceMissingException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

internal sealed class BillingEmailRequiredException(Guid userId) : Exception
{
    public Guid UserId { get; } = userId;
}

internal sealed class StripeRequestFailedException(string operation, string detail, Exception innerException)
    : Exception(detail, innerException)
{
    public string Operation { get; } = operation;
}

internal sealed class StripeNotConfiguredException(string detail, Exception innerException)
    : Exception(detail, innerException)
{
}

internal sealed class StripeCheckoutFailedException(string detail) : Exception(detail)
{
}

internal sealed class CheckoutSessionNotFoundException(string sessionId) : Exception
{
    public string SessionId { get; } = sessionId;
}

internal sealed class InvalidPriceIntervalException(Guid planId, string interval) : Exception
{
    public Guid PlanId { get; } = planId;

    public string Interval { get; } = interval;
}

internal sealed class PriceWindowOverlapException(Guid planId, string interval, string channel, string currency) : Exception
{
    public Guid PlanId { get; } = planId;

    public string Interval { get; } = interval;

    public string Channel { get; } = channel;

    public string Currency { get; } = currency;
}

internal sealed class ProviderIdsInvalidException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

internal sealed class PromotionNotFoundException(Guid promotionId) : Exception
{
    public Guid PromotionId { get; } = promotionId;
}

