namespace Kokenz.Web.Modules.Billing.App.Problems;

/// <summary>
/// Thrown when a plan cannot be found (or is not available).
/// </summary>
internal sealed class PlanNotFoundException(Guid planId) : Exception
{
    public Guid PlanId { get; } = planId;
}

/// <summary>
/// Thrown when attempting to create a plan using a key that already exists.
/// </summary>
internal sealed class PlanKeyAlreadyExistsException(string key) : Exception
{
    public string Key { get; } = key;
}

/// <summary>
/// Thrown when attempting to deactivate the current default plan.
/// </summary>
internal sealed class DefaultPlanCannotBeDeactivatedException(Guid planId) : Exception
{
    public Guid PlanId { get; } = planId;
}

/// <summary>
/// Thrown when attempting to set a default plan that is inactive.
/// </summary>
internal sealed class PlanMustBeActiveToSetDefaultException(Guid planId) : Exception
{
    public Guid PlanId { get; } = planId;
}

/// <summary>
/// Thrown when attempting to set trial days on a plan type that does not support trials.
/// </summary>
internal sealed class InvalidTrialDaysException(Guid planId, int trialDays) : Exception
{
    public Guid PlanId { get; } = planId;

    public int TrialDays { get; } = trialDays;
}

/// <summary>
/// Thrown when a plan price cannot be found (or is not available).
/// </summary>
internal sealed class PlanPriceNotFoundException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

/// <summary>
/// Thrown when a plan price exists but is not active/offerable.
/// </summary>
internal sealed class PlanPriceUnavailableException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

/// <summary>
/// Thrown when a checkout session is requested for a plan price that does not require payment.
/// </summary>
internal sealed class CheckoutNotRequiredException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

/// <summary>
/// Thrown when attempting to use a plan price for an unsupported channel.
/// </summary>
internal sealed class InvalidPlanChannelException(Guid planPriceId, string channel) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;

    public string Channel { get; } = channel;
}

/// <summary>
/// Thrown when a Stripe-backed plan price is missing required Stripe identifiers.
/// </summary>
internal sealed class StripePriceMissingException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

/// <summary>
/// Thrown when an operation requires a billing email but one is not available.
/// </summary>
internal sealed class BillingEmailRequiredException(Guid userId) : Exception
{
    public Guid UserId { get; } = userId;
}

/// <summary>
/// Thrown when a Stripe API request fails and should be surfaced as a gateway/proxy error.
/// </summary>
internal sealed class StripeRequestFailedException(string operation, string detail, Exception innerException)
    : Exception(detail, innerException)
{
    public string Operation { get; } = operation;
}

/// <summary>
/// Thrown when Stripe features are invoked but Stripe is not configured for the environment.
/// </summary>
internal sealed class StripeNotConfiguredException(string detail, Exception innerException)
    : Exception(detail, innerException)
{
}

/// <summary>
/// Thrown when Stripe checkout session creation fails in a provider-specific way.
/// </summary>
internal sealed class StripeCheckoutFailedException(string detail) : Exception(detail)
{
}

/// <summary>
/// Thrown when a provider checkout session cannot be found or is missing from the provider response.
/// </summary>
internal sealed class CheckoutSessionNotFoundException(string sessionId) : Exception
{
    public string SessionId { get; } = sessionId;
}

/// <summary>
/// Thrown when a plan price interval is incompatible with the plan type.
/// </summary>
internal sealed class InvalidPriceIntervalException(Guid planId, string interval) : Exception
{
    public Guid PlanId { get; } = planId;

    public string Interval { get; } = interval;
}

/// <summary>
/// Thrown when a plan price window overlaps another offer for the same plan/interval/channel/currency.
/// </summary>
internal sealed class PriceWindowOverlapException(Guid planId, string interval, string channel, string currency) : Exception
{
    public Guid PlanId { get; } = planId;

    public string Interval { get; } = interval;

    public string Channel { get; } = channel;

    public string Currency { get; } = currency;
}

/// <summary>
/// Thrown when provider identifiers are invalid for a plan price.
/// </summary>
internal sealed class ProviderIdsInvalidException(Guid planPriceId) : Exception
{
    public Guid PlanPriceId { get; } = planPriceId;
}

/// <summary>
/// Thrown when a promotion cannot be found (or is not available).
/// </summary>
internal sealed class PromotionNotFoundException(Guid promotionId) : Exception
{
    public Guid PromotionId { get; } = promotionId;
}
