using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.App.Problems;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class DisableChildProfile : Kokenz.Web.Shared.Auth.Profiles.DisableChildProfile
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/{profileId:guid}/disable",
                    async (HandlerInvoker handler, Guid profileId, CancellationToken cancellationToken) =>
                    {
                        var response = await handler.Execute<Request, Response>(
                            new Request(profileId),
                            cancellationToken);

                        return Results.Ok(response);
                    })
                .WithModuleName<DisableChildProfile>()
                .WithTags("Auth")
                .RequireAuthorization(IdentityPolicyNames.ParentProfile);
        }
    }

    internal sealed class Handler(IModuleDb db, IHandlerContextAccessor accessor)
        : HandlerBase(accessor), IHandler<Request, Response>
    {
        public async Task<Response> Execute(Request request, CancellationToken cancellationToken)
        {
            var userId = RequireUserId();
            var householdId = RequireHouseholdId();
            var profile = await db.Profiles
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(
                    candidate => candidate.HouseholdId == householdId && candidate.Id == request.ProfileId,
                    cancellationToken);

            if (profile is null || profile.DeletedOn is not null)
            {
                throw new ProfileNotFoundException(request.ProfileId);
            }

            if (profile.Type != ProfileType.Child)
            {
                throw new OnlyChildProfilesCanBeDisabledException(request.ProfileId);
            }

            profile.Deactivate(userId);
            await db.SaveChangesAsync(cancellationToken);

            return new Response(profile.Id, false);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private Guid RequireHouseholdId()
        {
            if (Context.HouseholdId is not { } householdId || householdId == Guid.Empty)
            {
                throw new InvalidOperationException("Active household context is required.");
            }

            return householdId;
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.ProfileId)
                .NotEmpty();
        }
    }
}


