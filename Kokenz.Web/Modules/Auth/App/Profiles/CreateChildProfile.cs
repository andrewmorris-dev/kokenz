using FluentValidation;
using Kokenz.Web.Modules.Auth.Data;
using Kokenz.Web.Modules.Auth.Domain.Model;
using Kokenz.Web.Platform.Core.Identity;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using Microsoft.EntityFrameworkCore;

namespace Kokenz.Web.Modules.Auth.App.Profiles;

internal class CreateChildProfile : Kokenz.Web.Shared.Auth.Profiles.CreateChildProfile
{
    public sealed class Endpoint : IEndpointRegistrar
    {
        public void MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/api/auth/profiles/children", async (HandlerInvoker handler, Request request, CancellationToken cancellationToken) =>
                {
                    var response = await handler.Execute<Request, Response>(request, cancellationToken);
                    return Results.Created($"/api/auth/profiles/{response.ProfileId:N}", response);
                })
                .WithModuleName<CreateChildProfile>()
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
            var householdId = await ResolveHouseholdIdAsync(userId, cancellationToken);
            var profile = Profile.CreateChild(householdId, request.Name);
            db.Profiles.Add(profile);
            await db.SaveChangesAsync(cancellationToken);
            return new Response(profile.Id);
        }

        private Guid RequireUserId()
        {
            if (string.IsNullOrWhiteSpace(Context.UserId) || !Guid.TryParse(Context.UserId, out var userId))
            {
                throw new InvalidOperationException("Authenticated user id is required.");
            }

            return userId;
        }

        private async Task<Guid> ResolveHouseholdIdAsync(Guid userId, CancellationToken cancellationToken)
        {
            if (Context.HouseholdId is { } householdId && householdId != Guid.Empty)
            {
                return householdId;
            }

            var owned = await db.HouseholdMembers
                .Where(member => member.UserId == userId && member.Role == HouseholdMemberRole.Owner)
                .Select(member => (Guid?)member.HouseholdId)
                .FirstOrDefaultAsync(cancellationToken);

            if (owned.HasValue)
            {
                return owned.Value;
            }

            var any = await db.HouseholdMembers
                .Where(member => member.UserId == userId)
                .Select(member => (Guid?)member.HouseholdId)
                .FirstOrDefaultAsync(cancellationToken);

            return any ?? throw new InvalidOperationException("Household membership is required to create a child profile.");
        }
    }

    internal sealed class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(request => request.Name)
                .NotEmpty()
                .Must(name => !string.IsNullOrWhiteSpace(name))
                .MaximumLength(Profile.Rules.NameMaxLength);
        }
    }
}


