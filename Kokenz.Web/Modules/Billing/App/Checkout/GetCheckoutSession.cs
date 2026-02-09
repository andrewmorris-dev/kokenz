using FluentValidation;
using Kokenz.Web.Modules.Billing.App.Problems;
using Kokenz.Web.Modules.Billing.Services.Providers.Stripe;
using Kokenz.Web.Platform.Core.Handler;
using Stripe;
using Stripe.Checkout;

namespace Kokenz.Web.Modules.Billing.App.Checkout;

internal class GetCheckoutSession : Kokenz.Web.Shared.Billing.Checkout.GetCheckoutSession
{
    internal sealed class Handler(
        IStripeCheckoutClient stripeClient,
        IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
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

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.SessionId)
                .NotEmpty();
        }
    }
}
