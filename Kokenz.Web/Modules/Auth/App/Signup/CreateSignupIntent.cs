using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Signup;

namespace Kokenz.Web.Modules.Auth.App.Signup;

internal class CreateSignupIntent : Kokenz.Web.Shared.Auth.Signup.CreateSignupIntent
{
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var intent = SignupIntent.Create(
                request.UserId,
                request.Email,
                request.Provider,
                request.PlanKey,
                request.PlanInterval,
                request.PlanPriceId,
                request.UtmSource,
                request.UtmMedium,
                request.UtmCampaign,
                request.UtmTerm,
                request.UtmContent,
                request.Referrer,
                request.UserAgent,
                request.IpAddress);

            db.SignupIntents.Add(intent);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(intent.Id);
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.Email)
                .NotEmpty()
                .MaximumLength(SignupIntent.Rules.EmailMaxLength);

            RuleFor(request => request.Provider)
                .NotEmpty()
                .MaximumLength(SignupIntent.Rules.ProviderMaxLength);
        }
    }
}
