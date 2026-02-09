using Kokenz.Web.Platform.Core.Endpoints;
using Microsoft.AspNetCore.Http;

namespace Kokenz.Web.Modules.Billing.App.Problems;

/// <summary>
/// Maps billing module exceptions to API problem descriptors.
/// </summary>
/// <remarks>
/// This mapper centralizes how billing use cases translate domain/application failures into stable HTTP status
/// codes and error codes for clients.
/// </remarks>
internal sealed class BillingExceptionProblemMapper : IExceptionProblemMapper
{
    /// <summary>
    /// Attempts to map a thrown exception into a <see cref="ProblemDescriptor"/>.
    /// </summary>
    public bool TryMap(Exception exception, out ProblemDescriptor problem)
    {
        switch (exception)
        {
            case PlanNotFoundException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status404NotFound,
                    "Plan not found.",
                    Detail: "Plan is not available.",
                    Code: "plan_not_found",
                    Extensions: BuildExtensions("plan", ex.PlanId.ToString("D")));
                return true;

            case PlanKeyAlreadyExistsException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Plan key already exists.",
                    Detail: "Plan key already exists.",
                    Code: "plan_key_exists",
                    Extensions: new Dictionary<string, object?> { ["key"] = ex.Key });
                return true;

            case DefaultPlanCannotBeDeactivatedException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Default plan cannot be deactivated.",
                    Detail: "Set another plan as default first.",
                    Code: "default_plan",
                    Extensions: BuildExtensions("plan", ex.PlanId.ToString("D")));
                return true;

            case PlanMustBeActiveToSetDefaultException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Plan must be active to be set as default.",
                    Detail: "Plan must be active to be set as default.",
                    Code: "plan_inactive",
                    Extensions: BuildExtensions("plan", ex.PlanId.ToString("D")));
                return true;

            case InvalidTrialDaysException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Invalid trial days.",
                    Detail: "Trial days are only supported for subscription plans.",
                    Code: "invalid_trial_days",
                    Extensions: new Dictionary<string, object?>
                    {
                        ["planId"] = ex.PlanId.ToString("D"),
                        ["trialDays"] = ex.TrialDays
                    });
                return true;

            case PlanPriceNotFoundException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status404NotFound,
                    "Plan price not found.",
                    Detail: "Plan price is not available.",
                    Code: "plan_price_not_found",
                    Extensions: BuildExtensions("plan_price", ex.PlanPriceId.ToString("D")));
                return true;

            case PlanPriceUnavailableException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Plan price unavailable.",
                    Detail: "Plan price is not active.",
                    Code: "plan_price_unavailable",
                    Extensions: BuildExtensions("plan_price", ex.PlanPriceId.ToString("D")));
                return true;

            case CheckoutNotRequiredException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Checkout not required.",
                    Detail: "Selected plan does not require payment.",
                    Code: "checkout_not_required",
                    Extensions: BuildExtensions("plan_price", ex.PlanPriceId.ToString("D")));
                return true;

            case InvalidPlanChannelException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Invalid plan channel.",
                    Detail: "Selected plan is not available for web checkout.",
                    Code: "invalid_plan_channel",
                    Extensions: new Dictionary<string, object?>
                    {
                        ["planPriceId"] = ex.PlanPriceId.ToString("D"),
                        ["channel"] = ex.Channel
                    });
                return true;

            case StripePriceMissingException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Stripe price missing.",
                    Detail: "Stripe price is not configured for the selected plan.",
                    Code: "stripe_price_missing",
                    Extensions: BuildExtensions("plan_price", ex.PlanPriceId.ToString("D")));
                return true;

            case BillingEmailRequiredException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Billing profile missing.",
                    Detail: "A billing email is required to start checkout.",
                    Code: "billing_email_required",
                    Extensions: BuildExtensions("user", ex.UserId.ToString("D")));
                return true;

            case StripeRequestFailedException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status502BadGateway,
                    "Stripe request failed.",
                    Detail: ex.Message,
                    Code: "stripe_error",
                    Extensions: new Dictionary<string, object?> { ["operation"] = ex.Operation });
                return true;

            case StripeNotConfiguredException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status503ServiceUnavailable,
                    "Stripe not configured.",
                    Detail: ex.Message,
                    Code: "stripe_not_configured");
                return true;

            case StripeCheckoutFailedException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status502BadGateway,
                    "Stripe checkout failed.",
                    Detail: ex.Message,
                    Code: "stripe_checkout_failed");
                return true;

            case CheckoutSessionNotFoundException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status404NotFound,
                    "Checkout session not found.",
                    Detail: "Stripe did not return a checkout session.",
                    Code: "checkout_session_not_found",
                    Extensions: new Dictionary<string, object?> { ["sessionId"] = ex.SessionId });
                return true;

            case InvalidPriceIntervalException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Invalid price interval.",
                    Detail: "Price interval does not match plan type.",
                    Code: "invalid_price_interval",
                    Extensions: new Dictionary<string, object?>
                    {
                        ["planId"] = ex.PlanId.ToString("D"),
                        ["interval"] = ex.Interval
                    });
                return true;

            case PriceWindowOverlapException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status409Conflict,
                    "Overlapping price window.",
                    Detail: "Price window overlaps an existing offerable price.",
                    Code: "price_window_overlap",
                    Extensions: new Dictionary<string, object?>
                    {
                        ["planId"] = ex.PlanId.ToString("D"),
                        ["interval"] = ex.Interval,
                        ["channel"] = ex.Channel,
                        ["currency"] = ex.Currency
                    });
                return true;

            case ProviderIdsInvalidException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status400BadRequest,
                    "Provider ids are invalid.",
                    Detail: "Provider ids are invalid.",
                    Code: "invalid_provider_ids",
                    Extensions: BuildExtensions("plan_price", ex.PlanPriceId.ToString("D")));
                return true;

            case PromotionNotFoundException ex:
                problem = new ProblemDescriptor(
                    StatusCodes.Status404NotFound,
                    "Promotion not found.",
                    Detail: "Promotion is not available.",
                    Code: "promotion_not_found",
                    Extensions: BuildExtensions("promotion", ex.PromotionId.ToString("D")));
                return true;

            default:
                problem = default!;
                return false;
        }
    }

    private static IReadOnlyDictionary<string, object?> BuildExtensions(string resource, string identifier)
        => new Dictionary<string, object?>
        {
            ["resource"] = resource,
            ["identifier"] = identifier
        };
}
