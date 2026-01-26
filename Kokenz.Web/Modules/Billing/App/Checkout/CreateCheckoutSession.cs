using Kokenz.Shared.Results;
using Kokenz.Web.Modules.Billing.Data;
using Kokenz.Web.Modules.Billing.Domain.Model;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Stripe;
using Stripe.Checkout;
using BillingPlan = Kokenz.Web.Modules.Billing.Domain.Model.Plan;

namespace Kokenz.Web.Modules.Billing.App.Checkout;

internal class CreateCheckoutSession : Kokenz.Web.Shared.Billing.Checkout.CreateCheckoutSession
{
    internal sealed class Handler(
        IModuleDb db,
        IStripeCheckoutClient stripeClient,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Result<Response>>
    {
        public async Task<Result<Response>> Execute(Request request, CancellationToken cancellationToken)
        {
            if (request.UserId == Guid.Empty)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Invalid request.",
                    "User id is required.",
                    StatusCodes.Status400BadRequest));
            }

            if (request.PlanPriceId == Guid.Empty)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Invalid request.",
                    "Plan price id is required.",
                    StatusCodes.Status400BadRequest));
            }

            if (string.IsNullOrWhiteSpace(request.SuccessUrl) || string.IsNullOrWhiteSpace(request.CancelUrl))
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Invalid request.",
                    "Success and cancel URLs are required.",
                    StatusCodes.Status400BadRequest));
            }

            var now = DateTimeOffset.UtcNow;

            var price = await db.PlanPrices
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == request.PlanPriceId, cancellationToken);
            if (price is null || price.DeletedOn is not null)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Plan price not found.",
                    "Plan price is not available.",
                    StatusCodes.Status404NotFound));
            }

            if (price.InactivatedOn is not null ||
                (price.StartsOn.HasValue && price.StartsOn.Value > now) ||
                (price.EndsOn.HasValue && price.EndsOn.Value <= now))
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Plan price unavailable.",
                    "Plan price is not active.",
                    StatusCodes.Status409Conflict));
            }

            if (price.AmountCents == 0 || price.Provider == PaymentProvider.None)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Checkout not required.",
                    "Selected plan does not require payment.",
                    StatusCodes.Status400BadRequest));
            }

            if (price.Channel != PlanChannel.Web)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Invalid plan channel.",
                    "Selected plan is not available for web checkout.",
                    StatusCodes.Status400BadRequest));
            }

            if (price.Provider != PaymentProvider.Stripe || string.IsNullOrWhiteSpace(price.ProviderPriceId))
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Stripe price missing.",
                    "Stripe price is not configured for the selected plan.",
                    StatusCodes.Status409Conflict));
            }

            var plan = await db.Plans
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(candidate => candidate.Id == price.PlanId, cancellationToken);
            if (plan is null || plan.DeletedOn is not null || plan.InactivatedOn is not null)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Plan not found.",
                    "Plan is not available.",
                    StatusCodes.Status404NotFound));
            }

            string? customerId;
            try
            {
                customerId = await EnsureCustomerAsync(request, cancellationToken);
            }
            catch (StripeException ex)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Stripe rejected customer.",
                    ex.Message,
                    StatusCodes.Status502BadGateway));
            }
            catch (InvalidOperationException ex)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Stripe not configured.",
                    ex.Message,
                    StatusCodes.Status503ServiceUnavailable));
            }
            catch (Exception ex)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Checkout failed.",
                    ex.Message,
                    StatusCodes.Status500InternalServerError));
            }

            if (string.IsNullOrWhiteSpace(customerId))
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Billing profile missing.",
                    "A billing email is required to start checkout.",
                    StatusCodes.Status400BadRequest));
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
                return Result<Response>.Failure(new ResultProblem(
                    "Stripe rejected checkout.",
                    ex.Message,
                    StatusCodes.Status502BadGateway));
            }
            catch (InvalidOperationException ex)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Stripe not configured.",
                    ex.Message,
                    StatusCodes.Status503ServiceUnavailable));
            }
            catch (Exception ex)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Checkout failed.",
                    ex.Message,
                    StatusCodes.Status500InternalServerError));
            }

            if (string.IsNullOrWhiteSpace(session.Url))
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Stripe checkout failed.",
                    "Stripe did not return a checkout URL.",
                    StatusCodes.Status502BadGateway));
            }

            return Result<Response>.Success(new Response(session.Url, session.Id, customerId));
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
}
