using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Handler;
using Kokenz.Web.Shared.Auth.Signup;

namespace Kokenz.Web.Modules.Auth.App.Signup;

/// <summary>
/// Auth module use case for recording a signup intent.
/// </summary>
internal class CreateSignupIntent : Kokenz.Web.Shared.Auth.Signup.CreateSignupIntent
{
    /// <summary>
    /// Creates and persists a <see cref="SignupIntent"/> record.
    /// </summary>
    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        /// <summary>
        /// Records a signup intent for auditing and resume/checkout correlation.
        /// </summary>
        /// <param name="request">The create intent request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>The id of the created signup intent.</returns>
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

    /// <summary>
    /// Validates a <see cref="Request"/> prior to handler execution.
    /// </summary>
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
