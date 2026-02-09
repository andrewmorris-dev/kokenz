using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Signup;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Signup;

/// <summary>
/// Auth module use case for setting account access status based on entitlements/billing state.
/// </summary>
internal class SetAccountAccess : Kokenz.Web.Shared.Auth.Signup.SetAccountAccess
{
    /// <summary>
    /// Creates or updates the user's account access record.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Applies the supplied account access status for the target user.
        /// </summary>
        /// <param name="request">The set access request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The id and resulting status of the access record.</returns>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var access = await db.AccountAccesses
                .FirstOrDefaultAsync(candidate => candidate.UserId == request.UserId, cancellationToken);

            var now = DateTimeOffset.UtcNow;
            if (access is null)
            {
                access = AccountAccess.Create(
                    request.UserId,
                    request.Status,
                    request.Reason,
                    request.CheckoutSessionId,
                    now);
                db.AccountAccesses.Add(access);
            }
            else
            {
                access.SetStatus(request.Status, request.Reason, request.CheckoutSessionId, now);
            }

            await db.SaveChangesAsync(cancellationToken);

            return new Response(access.Id, access.Status);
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
        }
    }
}
