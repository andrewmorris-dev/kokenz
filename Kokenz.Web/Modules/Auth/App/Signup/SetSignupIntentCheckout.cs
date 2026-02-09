using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Signup;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Signup;

/// <summary>
/// Auth module use case for recording checkout session information against a signup intent.
/// </summary>
internal class SetSignupIntentCheckout : Kokenz.Web.Shared.Auth.Signup.SetSignupIntentCheckout
{
    /// <summary>
    /// Finds and updates a signup intent with checkout session details.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Records checkout session id and URL for a matching signup intent.
        /// </summary>
        /// <remarks>
        /// When the intent is already completed, checkout details are not overwritten.
        /// </remarks>
        /// <param name="request">The update request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The updated intent id and whether an update occurred.</returns>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var intent = await FindIntentAsync(db, request, cancellationToken);
            if (intent is null)
            {
                return new Response(null, false);
            }

            if (intent.Status != SignupIntentStatus.Completed)
            {
                intent.MarkCheckoutStarted(request.CheckoutSessionId, request.CheckoutUrl);
            }

            await db.SaveChangesAsync(cancellationToken);

            return new Response(intent.Id, true);
        }

        private static async Task<SignupIntent?> FindIntentAsync(
            IModuleDb db,
            Request request,
            CancellationToken cancellationToken)
        {
            if (request.IntentId.HasValue)
            {
                var byId = await db.SignupIntents
                    .FirstOrDefaultAsync(intent => intent.Id == request.IntentId.Value, cancellationToken);
                if (byId is not null)
                {
                    return byId;
                }
            }

            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                var normalizedEmail = request.Email.Trim();
                return await db.SignupIntents
                    .Where(intent => intent.Email == normalizedEmail)
                    .OrderByDescending(intent => intent.CreatedOn)
                    .FirstOrDefaultAsync(cancellationToken);
            }

            return null;
        }
    }
}
