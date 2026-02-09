using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Signup;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Signup;

/// <summary>
/// Auth module use case for retrieving a signup intent by id or email.
/// </summary>
internal class GetSignupIntent : Kokenz.Web.Shared.Auth.Signup.GetSignupIntent
{
    /// <summary>
    /// Queries signup intents and returns the most relevant match.
    /// </summary>
    internal sealed class Handler(IModuleDbReadOnly db) : IHandler<Request, Response?>
    {
        /// <summary>
        /// Loads a signup intent by id when provided, otherwise by the most recent intent for a given email.
        /// </summary>
        /// <param name="request">The lookup request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The signup intent response, or <c>null</c> when no match is found.</returns>
        public async Task<Response?> Execute(Request request, CancellationToken cancellationToken)
        {
            var intent = await FindIntentAsync(db, request, cancellationToken);
            if (intent is null)
            {
                return null;
            }

            return new Response(
                intent.Id,
                intent.UserId,
                intent.Email,
                intent.PlanKey,
                intent.PlanInterval,
                intent.PlanPriceId,
                intent.Status.ToString().ToLowerInvariant());
        }

        private static async Task<Domain.Model.SignupIntent?> FindIntentAsync(
            IModuleDbReadOnly db,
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
