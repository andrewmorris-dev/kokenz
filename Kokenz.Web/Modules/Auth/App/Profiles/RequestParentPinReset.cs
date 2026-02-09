using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

/// <summary>
/// Auth module use case for initiating the parent PIN reset flow.
/// </summary>
/// <remarks>
/// This endpoint is anonymous and returns a generic response regardless of whether the email exists to prevent account enumeration.
/// </remarks>
internal class RequestParentPinReset : Kokenz.Web.Shared.Auth.Profiles.RequestParentPinReset
{
    /// <summary>
    /// Registers the Auth module HTTP endpoint for requesting a parent PIN reset.
    /// </summary>
    public sealed class Endpoint : IEndpointRegistrar
    {
        /// <summary>
        /// Maps <c>POST /api/auth/profiles/parent/pin/reset</c>.
        /// </summary>
        /// <remarks>
        /// This is a module API endpoint (not the Gateway BFF). Failures are mapped to RFC7807 <c>ProblemDetails</c>.
        /// The response is intentionally non-descriptive to prevent account enumeration.
        /// </remarks>
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/parent/pin/reset",
                    async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                    {
                        var response = await handler.Execute<Request, Response>(request, cancellationToken);
                        return Results.Accepted(value: response);
                    })
                .WithModuleName<RequestParentPinReset>()
                .WithTags("Auth")
                .AllowAnonymous();
        }
    }

    /// <summary>
    /// Generates a reset token for the identified user and records a reset request against the parent profile.
    /// </summary>
    internal sealed class Handler(UserManager<AppUser> userManager, IModuleDb db, IHandlerContextAccessor contextAccessor) : IHandler<Request, Response>
    {
        /// <summary>
        /// Issues a parent PIN reset token and persists a reset request event when applicable.
        /// </summary>
        /// <param name="request">The reset request.</param>
        /// <param name="cancellationToken">Token used to cancel the operation.</param>
        /// <returns>An empty response regardless of whether a matching account exists.</returns>
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var user = await userManager.FindByEmailAsync(request.Email);
            if (user is not null)
            {
                var parentProfile = await db.Profiles
                    .Join(
                        db.Households.Where(household => household.OwnerUserId == user.Id && household.DeletedOn == null),
                        profile => profile.HouseholdId,
                        household => household.Id,
                        (profile, _) => profile)
                    .FirstOrDefaultAsync(profile => profile.Type == ProfileType.Parent, cancellationToken);

                if (parentProfile is null)
                {
                    return new Response();
                }

                var token = await userManager.GenerateUserTokenAsync(user, TokenOptions.DefaultProvider, AuthTokenPurposes.ParentPinReset);

                var email = user.Email ?? request.Email;
                var requestId = ResolveRequestId(contextAccessor.Current?.RequestId);
                parentProfile.RequestParentPinReset(email, token, requestId);
                await db.SaveChangesAsync(cancellationToken);
            }

            return new Response();
        }

        private static Guid ResolveRequestId(string? requestId)
        {
            return Guid.TryParse(requestId, out var parsed)
                ? parsed
                : Guid.NewGuid();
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
                .EmailAddress();
        }
    }
}
