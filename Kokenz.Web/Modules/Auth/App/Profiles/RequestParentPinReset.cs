using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Modules.Auth.Services;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class RequestParentPinReset : Kokenz.Web.Shared.Auth.Profiles.RequestParentPinReset
{
    public sealed class Endpoint : IEndpointRegistrar
    {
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

    internal sealed class Handler(UserManager<AppUser> userManager, IModuleDb db, IHandlerContextAccessor contextAccessor) : IHandler<Request, Response>
    {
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
