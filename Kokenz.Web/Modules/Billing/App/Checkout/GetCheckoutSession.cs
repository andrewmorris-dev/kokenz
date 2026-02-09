using FluentValidation;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Platform.Core.Handler;
using Stripe;
using Stripe.Checkout;

namespace Kokenz.Web.Modules.Billing.App.Checkout;

/// <summary>
/// Billing module use case for retrieving a checkout session from the payment provider (Stripe).
/// </summary>
internal class GetCheckoutSession : Kokenz.Web.Shared.Billing.Checkout.GetCheckoutSession
{
    /// <summary>
    /// Fetches checkout session details from the provider.
    /// </summary>
    internal sealed class Handler(
        IStripeCheckoutClient stripeClient,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Retrieves checkout session details by provider session id.
        /// </summary>
        /// <param name="request">The session lookup request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The provider session details.</returns>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            Session session;
            try
            {
                session = await stripeClient.GetSessionAsync(request.SessionId, cancellationToken: cancellationToken);
            }
            catch (StripeException ex)
            {
                throw new StripeRequestFailedException("get_checkout_session", ex.Message, ex);
            }
            catch (InvalidOperationException ex)
            {
                throw new StripeNotConfiguredException(ex.Message, ex);
            }

            if (session is null)
            {
                throw new CheckoutSessionNotFoundException(request.SessionId);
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

            return response;
        }
    }

    /// <summary>
    /// Validates a <see cref="Request"/> prior to handler execution.
    /// </summary>
    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.SessionId)
                .NotEmpty();
        }
    }
}
