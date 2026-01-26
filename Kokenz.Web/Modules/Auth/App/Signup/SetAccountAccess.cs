using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Signup;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Signup;

internal class SetAccountAccess : Kokenz.Web.Shared.Auth.Signup.SetAccountAccess
{
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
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

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.UserId)
                .NotEmpty();
        }
    }
}
