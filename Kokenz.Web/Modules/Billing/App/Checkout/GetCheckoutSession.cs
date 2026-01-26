using Kokenz.Shared.Results;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.AspNetCore.Http;
using Stripe;
using Stripe.Checkout;

namespace Kokenz.Web.Modules.Billing.App.Checkout;

internal class GetCheckoutSession : Kokenz.Web.Shared.Billing.Checkout.GetCheckoutSession
{
    internal sealed class Handler(
        IStripeCheckoutClient stripeClient,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Result<Response>>
    {
        public async Task<Result<Response>> Execute(Request request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.SessionId))
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Invalid request.",
                    "Checkout session id is required.",
                    StatusCodes.Status400BadRequest));
            }

            Session session;
            try
            {
                session = await stripeClient.GetSessionAsync(request.SessionId, cancellationToken: cancellationToken);
            }
            catch (StripeException ex)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Stripe lookup failed.",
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
                    "Checkout lookup failed.",
                    ex.Message,
                    StatusCodes.Status500InternalServerError));
            }

            if (session is null)
            {
                return Result<Response>.Failure(new ResultProblem(
                    "Checkout session not found.",
                    "Stripe did not return a checkout session.",
                    StatusCodes.Status404NotFound));
            }

            var metadata = session.Metadata is null
                ? null
                : new Dictionary<string, string>(session.Metadata);

            var response = new Response(
                session.Id,
                session.Status ?? "unknown",
                session.PaymentStatus ?? "unknown",
                session.Mode ?? "unknown",
                session.CustomerId,
                session.SubscriptionId,
                session.PaymentIntentId,
                session.Currency,
                session.AmountTotal,
                metadata);

            return Result<Response>.Success(response);
        }
    }
}
