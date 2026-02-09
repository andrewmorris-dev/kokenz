using FluentValidation;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;
using Stripe;
using Stripe.Checkout;
using BillingPlan = Kokenz.Web.Modules.Billing.Domain.Model.Plan;

namespace Kokenz.Web.Modules.Billing.App.Checkout;

/// <summary>
/// Billing module use case for creating a payment provider checkout session for a plan price.
/// </summary>
internal class CreateCheckoutSession : Kokenz.Web.Shared.Billing.Checkout.CreateCheckoutSession
{
    /// <summary>
    /// Validates the plan/price state and creates a provider checkout session (Stripe).
    /// </summary>
    internal sealed class Handler(
        IModuleDb db,
        IStripeCheckoutClient stripeClient,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Creates a checkout session URL for the requested plan price.
        /// </summary>
        /// <remarks>
        /// Ensures the plan price exists and is available for web checkout, ensures a provider customer exists (when required),
        /// and uses idempotency keys to avoid duplicate provider resources.
        /// </remarks>
        /// <param name="request">The checkout request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The provider checkout URL and identifiers.</returns>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var now = DateTimeOffset.UtcNow;

            var price = await db.PlanPrices
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanPriceId, cancellationToken);
            if (price is null || price.DeletedOn is not null)
            {
                throw new PlanPriceNotFoundException(request.PlanPriceId);
            }

            if (price.InactivatedOn is not null ||
                (price.StartsOn.HasValue && price.StartsOn.Value > now) ||
                (price.EndsOn.HasValue && price.EndsOn.Value <= now))
            {
                throw new PlanPriceUnavailableException(request.PlanPriceId);
            }

            if (price.AmountCents == 0 || price.Provider == PaymentProvider.None)
            {
                throw new CheckoutNotRequiredException(request.PlanPriceId);
            }

            if (price.Channel != PlanChannel.Web)
            {
                throw new InvalidPlanChannelException(
                    request.PlanPriceId,
                    price.Channel.ToString().ToLowerInvariant());
            }

            if (price.Provider != PaymentProvider.Stripe || string.IsNullOrWhiteSpace(price.ProviderPriceId))
            {
                throw new StripePriceMissingException(request.PlanPriceId);
            }

            var plan = await db.Plans
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == price.PlanId, cancellationToken);
            if (plan is null || plan.DeletedOn is not null || plan.InactivatedOn is not null)
            {
                throw new PlanNotFoundException(price.PlanId);
            }

            string? customerId;
            try
            {
                customerId = await EnsureCustomerAsync(request, cancellationToken);
            }
            catch (StripeException ex)
            {
                throw new StripeRequestFailedException("create_customer", ex.Message, ex);
            }
            catch (InvalidOperationException ex)
            {
                throw new StripeNotConfiguredException(ex.Message, ex);
            }

            if (string.IsNullOrWhiteSpace(customerId))
            {
                throw new BillingEmailRequiredException(request.UserId);
            }

            var sessionOptions = new SessionCreateOptions
            {
                Mode = plan.Type == PlanType.Subscription ? "subscription" : "payment",
                SuccessUrl = request.SuccessUrl,
                CancelUrl = request.CancelUrl,
                Customer = customerId,
                ClientReferenceId = request.UserId.ToString("D"),
                AllowPromotionCodes = true,
                LineItems =
                [
                    new SessionLineItemOptions
                    {
                        Price = price.ProviderPriceId,
                        Quantity = 1
                    }
                ],
                Metadata = BuildMetadata(request, plan, price)
            };

            if (plan.Type == PlanType.Subscription && plan.TrialDays > 0)
            {
                sessionOptions.SubscriptionData = new SessionSubscriptionDataOptions
                {
                    TrialPeriodDays = plan.TrialDays
                };
            }

            Session session;
            try
            {
                var requestOptions = BuildRequestOptions(request, plan, price);
                session = await stripeClient.CreateSessionAsync(sessionOptions, requestOptions, cancellationToken);
            }
            catch (StripeException ex)
            {
                throw new StripeRequestFailedException("create_checkout_session", ex.Message, ex);
            }
            catch (InvalidOperationException ex)
            {
                throw new StripeNotConfiguredException(ex.Message, ex);
            }

            if (string.IsNullOrWhiteSpace(session.Url))
            {
                throw new StripeCheckoutFailedException("Stripe did not return a checkout URL.");
            }

            return new Response(session.Url, session.Id, customerId);
        }

        private async Task<string?> EnsureCustomerAsync(Request request, CancellationToken cancellationToken)
        {
            var customer = await db.ProviderCustomers
                .SingleOrDefaultAsync(
                    candidate => candidate.UserId == request.UserId && candidate.Provider == PaymentProvider.Stripe,
                    cancellationToken);

            if (customer is not null)
            {
                return customer.ProviderCustomerId;
            }

            if (string.IsNullOrWhiteSpace(request.CustomerEmail))
            {
                return null;
            }

            var options = new CustomerCreateOptions
            {
                Email = request.CustomerEmail.Trim(),
                Metadata = new Dictionary<string, string>
                {
                    ["user_id"] = request.UserId.ToString("D")
                }
            };

            var requestOptions = new RequestOptions
            {
                IdempotencyKey = $"kokenz:stripe:customer:{request.UserId:D}"
            };

            var stripeCustomer = await stripeClient.CreateCustomerAsync(options, requestOptions, cancellationToken);
            var created = ProviderCustomer.Create(request.UserId, PaymentProvider.Stripe, stripeCustomer.Id);
            db.ProviderCustomers.Add(created);
            await db.SaveChangesAsync(cancellationToken);

            return created.ProviderCustomerId;
        }

        private static Dictionary<string, string> BuildMetadata(Request request, BillingPlan plan, PlanPrice price)
        {
            var metadata = new Dictionary<string, string>
            {
                ["user_id"] = request.UserId.ToString("D"),
                ["plan_id"] = plan.Id.ToString("D"),
                ["plan_key"] = plan.Key,
                ["plan_price_id"] = price.Id.ToString("D"),
                ["plan_interval"] = price.Interval.ToString().ToLowerInvariant()
            };

            if (request.SignupIntentId.HasValue)
            {
                metadata["signup_intent_id"] = request.SignupIntentId.Value.ToString("D");
            }

            return metadata;
        }

        private static RequestOptions BuildRequestOptions(Request request, BillingPlan plan, PlanPrice price)
        {
            var key = string.Join(
                ":",
                "kokenz",
                "stripe",
                "checkout",
                plan.Key,
                price.Interval.ToString().ToLowerInvariant(),
                price.Id.ToString("N"),
                request.UserId.ToString("N"),
                request.SignupIntentId?.ToString("N") ?? "intent-none");

            return new RequestOptions
            {
                IdempotencyKey = key
            };
        }
    }

    /// <summary>
    /// Validates a <see cref="Request"/> prior to handler execution.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.UserId)
                .NotEmpty();

            RuleFor(request => request.PlanPriceId)
                .NotEmpty();

            RuleFor(request => request.SuccessUrl)
                .NotEmpty();

            RuleFor(request => request.CancelUrl)
                .NotEmpty();
        }
    }
}
